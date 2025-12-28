using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using ECommerceApp.Data;
using ECommerceApp.Models;
using ECommerceApp.ViewModels;
using System.Threading.Tasks;
using System.Linq;
using System;
using ECommerceApp.Services;

namespace ECommerceApp.Controllers
{
    [Authorize]
    public class CheckoutController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IPdfService _pdfService;

        public CheckoutController(ApplicationDbContext context, IPdfService pdfService)
        {
            _context = context;
            _pdfService = pdfService;
        }

        private int GetUserId()
        {
            var claim = User.FindFirst(ClaimTypes.NameIdentifier);
            return claim == null ? 0 : int.Parse(claim.Value);
        }

        // GET: /Checkout - Étape 1: Informations et choix
        public async Task<IActionResult> Index()
        {
            var userId = GetUserId();
            if (userId == 0) return RedirectToAction("Login", "Account");

            var panier = await _context.Paniers
                .Include(p => p.Articles).ThenInclude(a => a.Variante).ThenInclude(v => v.Produit)
                .FirstOrDefaultAsync(p => p.IdUtilisateur == userId);

            if (panier == null || !panier.Articles.Any())
            {
                TempData["ErrorMessage"] = "Votre panier est vide.";
                return RedirectToAction("Index", "Panier");
            }

            var utilisateur = await _context.Utilisateurs
                .Include(u => u.Adresses)
                .FirstOrDefaultAsync(u => u.IdUtilisateur == userId);

            var modes = await _context.ModesLivraison.ToListAsync();

            var model = new CheckoutViewModel
            {
                Utilisateur = utilisateur,
                Panier = panier,
                ModesLivraison = modes,
                Adresses = utilisateur.Adresses.ToList()
            };

            ViewBag.CartCount = panier.Articles.Sum(a => a.Quantite);
            return View(model);
        }

        // POST: Ajouter une nouvelle adresse pendant le checkout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AjouterAdresse(AdresseViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Veuillez remplir tous les champs obligatoires.";
                return RedirectToAction(nameof(Index));
            }

            var userId = GetUserId();
            var adresse = new Adresse
            {
                IdUtilisateur = userId,
                Rue = model.Rue,
                Ville = model.Ville,
                CodePostal = model.CodePostal,
                Pays = model.Pays ?? "Maroc",
                EstDefaut = model.EstDefaut
            };

            if (adresse.EstDefaut)
            {
                var autresAdresses = await _context.Adresses
                    .Where(a => a.IdUtilisateur == userId)
                    .ToListAsync();
                foreach (var a in autresAdresses)
                    a.EstDefaut = false;
            }

            _context.Adresses.Add(adresse);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Adresse ajoutée avec succès.";
            return RedirectToAction(nameof(Index));
        }

        // POST: Passer la commande
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PlaceOrder(int idAdresse, int idModeLivraison)
        {
            var userId = GetUserId();
            if (userId == 0) return RedirectToAction("Login", "Account");

            var panier = await _context.Paniers
                .Include(p => p.Articles).ThenInclude(a => a.Variante).ThenInclude(v => v.Produit)
                .FirstOrDefaultAsync(p => p.IdUtilisateur == userId);

            if (panier == null || !panier.Articles.Any())
            {
                TempData["ErrorMessage"] = "Votre panier est vide.";
                return RedirectToAction("Index", "Panier");
            }

            var adresse = await _context.Adresses.FindAsync(idAdresse);
            if (adresse == null || adresse.IdUtilisateur != userId)
            {
                TempData["ErrorMessage"] = "Adresse de livraison invalide.";
                return RedirectToAction(nameof(Index));
            }

            var mode = await _context.ModesLivraison.FindAsync(idModeLivraison);
            if (mode == null)
            {
                TempData["ErrorMessage"] = "Mode de livraison invalide.";
                return RedirectToAction(nameof(Index));
            }

            // Vérifier le stock
            foreach (var article in panier.Articles)
            {
                if (article.Variante.QuantiteStock < article.Quantite)
                {
                    TempData["ErrorMessage"] = $"Stock insuffisant pour '{article.Variante.Produit?.Nom}'";
                    return RedirectToAction("Index", "Panier");
                }
            }

            // Créer la commande
            var commande = new Commande
            {
                IdUtilisateur = userId,
                DateCommande = DateTime.Now,
                FraisLivraison = mode.Frais,
                IdModeLivraison = mode.IdModeLivraison,
                Statut = "EnAttente",
                AdresseLivraisonSnapshot = $"{adresse.Rue}, {adresse.Ville}, {adresse.CodePostal}, {adresse.Pays}",
                NumeroSuivi = GenerateTrackingNumber(),
                MontantTotal = 0m
            };

            // Conserver les lignes et décrémenter le stock
            decimal montantTotal = 0m;

            foreach (var article in panier.Articles.ToList())
            {
                var prixUnitaire = article.Variante.Produit.PrixBase + article.Variante.AjustementPrix;

                var ligne = new LigneCommande
                {
                    Quantite = article.Quantite,
                    PrixUnitaire = prixUnitaire,
                    Variante = article.Variante
                };

                // Ajouter la ligne à la commande
                commande.Lignes.Add(ligne);

                montantTotal += prixUnitaire * article.Quantite;

                // Décrémenter le stock (la variante est suivie par le contexte)
                article.Variante.QuantiteStock -= article.Quantite;
            }

            commande.MontantTotal = montantTotal + mode.Frais;

            _context.Commandes.Add(commande);
            await _context.SaveChangesAsync();

            // Vider le panier
            _context.ArticlesPanier.RemoveRange(panier.Articles);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Confirmation), new { id = commande.IdCommande });
        }

        // GET: Confirmation de commande avec option facture
        public async Task<IActionResult> Confirmation(int id)
        {
            var userId = GetUserId();
            var commande = await _context.Commandes
                .Include(c => c.Utilisateur)
                .Include(c => c.ModeLivraison)
                .Include(c => c.Lignes).ThenInclude(l => l.Variante).ThenInclude(v => v.Produit)
                .FirstOrDefaultAsync(c => c.IdCommande == id && c.IdUtilisateur == userId);

            if (commande == null) return NotFound();

            ViewBag.CartCount = 0;
            return View(commande);
        }

        // GET: Télécharger la facture PDF (Réel)
        public async Task<IActionResult> TelechargerFacture(int id)
        {
            var userId = GetUserId();
            var commande = await _context.Commandes
                .Include(c => c.Utilisateur)
                .Include(c => c.ModeLivraison)
                .Include(c => c.Lignes).ThenInclude(l => l.Variante).ThenInclude(v => v.Produit)
                .FirstOrDefaultAsync(c => c.IdCommande == id && c.IdUtilisateur == userId);

            if (commande == null) return NotFound();

            var pdfBytes = _pdfService.GenerateFacture(commande);
            return File(pdfBytes, "application/pdf", $"Facture_{commande.IdCommande:D6}.pdf");
        }

        private string GenerateTrackingNumber()
        {
            return $"TRK{DateTime.Now:yyyyMMddHHmmss}{new Random().Next(1000, 9999)}";
        }
    }
}
