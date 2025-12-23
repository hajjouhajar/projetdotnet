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

namespace ECommerceApp.Controllers
{
    [Authorize]
    public class CheckoutController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CheckoutController(ApplicationDbContext context)
        {
            _context = context;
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

        // GET: Télécharger la facture PDF
        public async Task<IActionResult> TelechargerFacture(int id)
        {
            var userId = GetUserId();
            var commande = await _context.Commandes
                .Include(c => c.Utilisateur)
                .Include(c => c.ModeLivraison)
                .Include(c => c.Lignes).ThenInclude(l => l.Variante).ThenInclude(v => v.Produit)
                .FirstOrDefaultAsync(c => c.IdCommande == id && c.IdUtilisateur == userId);

            if (commande == null) return NotFound();

            var pdfBytes = GenerateInvoicePDF(commande);
            return File(pdfBytes, "application/pdf", $"Facture_{commande.IdCommande}.pdf");
        }

        private string GenerateTrackingNumber()
        {
            return $"TRK{DateTime.Now:yyyyMMddHHmmss}{new Random().Next(1000, 9999)}";
        }

        private byte[] GenerateInvoicePDF(Commande commande)
        {
            // Implémentation simplifiée - utilisez iTextSharp ou QuestPDF pour une vraie facture
            var html = $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'>
    <title>Facture #{commande.IdCommande}</title>
    <style>
        body {{ font-family: Arial, sans-serif; margin: 40px; }}
        .header {{ text-align: center; margin-bottom: 30px; }}
        .info {{ margin-bottom: 20px; }}
        table {{ width: 100%; border-collapse: collapse; margin-top: 20px; }}
        th, td {{ border: 1px solid #ddd; padding: 8px; text-align: left; }}
        th {{ background-color: #f2f2f2; }}
        .total {{ text-align: right; font-weight: bold; font-size: 18px; margin-top: 20px; }}
    </style>
</head>
<body>
    <div class='header'>
        <h1>FACTURE</h1>
        <p>N° {commande.IdCommande}</p>
        <p>Date: {commande.DateCommande:dd/MM/yyyy}</p>
    </div>
    
    <div class='info'>
        <h3>Client:</h3>
        <p>{commande.Utilisateur.Prenom} {commande.Utilisateur.Nom}</p>
        <p>{commande.Utilisateur.Email}</p>
        <p>{commande.Utilisateur.Telephone}</p>
    </div>

    <div class='info'>
        <h3>Adresse de livraison:</h3>
        <p>{commande.AdresseLivraisonSnapshot}</p>
    </div>

    <table>
        <tr>
            <th>Produit</th>
            <th>Quantité</th>
            <th>Prix unitaire</th>
            <th>Total</th>
        </tr>";

            foreach (var ligne in commande.Lignes)
            {
                html += $@"
        <tr>
            <td>{ligne.Variante.Produit.Nom}</td>
            <td>{ligne.Quantite}</td>
            <td>{ligne.PrixUnitaire:C}</td>
            <td>{(ligne.PrixUnitaire * ligne.Quantite):C}</td>
        </tr>";
            }

            html += $@"
        <tr>
            <td colspan='3' style='text-align: right;'><strong>Frais de livraison:</strong></td>
            <td>{commande.FraisLivraison:C}</td>
        </tr>
        <tr>
            <td colspan='3' style='text-align: right;'><strong>TOTAL TTC:</strong></td>
            <td><strong>{commande.MontantTotal:C}</strong></td>
        </tr>
    </table>

    <div class='total'>
        <p>Numéro de suivi: {commande.NumeroSuivi}</p>
        <p>Mode de livraison: {commande.ModeLivraison?.Nom}</p>
    </div>
</body>
</html>";

            // Convertir HTML en PDF (nécessite une bibliothèque comme iTextSharp ou DinkToPdf)
            // Pour l'instant, retourne le HTML encodé en bytes
            return System.Text.Encoding.UTF8.GetBytes(html);
        }
    }
}