using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using ECommerceApp.Data;
using ECommerceApp.Models;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;

using ECommerceApp.Services;

namespace ECommerceApp.Controllers.Admin
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    [Route("Admin/Commandes")]
    public class CommandesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IPdfService _pdfService;

        public CommandesController(ApplicationDbContext context, IPdfService pdfService)
        {
            _context = context;
            _pdfService = pdfService;
        }

        // GET: Toutes les commandes avec filtres
        [HttpGet("")]
        public async Task<IActionResult> Index(string statut = "", string search = "", int page = 1, int pageSize = 20)
        {
            var query = _context.Commandes
                .Include(c => c.Utilisateur)
                .Include(c => c.ModeLivraison)
                .Include(c => c.Lignes)
                .AsQueryable();

            if (!string.IsNullOrEmpty(statut) && statut != "Tous")
            {
                query = query.Where(c => c.Statut == statut);
            }

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(c =>
                    c.IdCommande.ToString().Contains(search) ||
                    c.Utilisateur.Nom.Contains(search) ||
                    c.Utilisateur.Email.Contains(search) ||
                    c.NumeroSuivi.Contains(search));
            }

            var totalItems = await query.CountAsync();
            var commandes = await query
                .OrderByDescending(c => c.DateCommande)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.Statut = statut;
            ViewBag.Search = search;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            ViewBag.TotalItems = totalItems;

            // Liste des statuts disponibles
            ViewBag.Statuts = new List<string> { "EnAttente", "Validee", "EnPreparation", "Expediee", "Livree", "Annulee" };

            return View(commandes);
        }

        // GET: Détails d'une commande
        [HttpGet("Details/{id}")]
        public async Task<IActionResult> Details(int id)
        {
            var commande = await _context.Commandes
                .Include(c => c.Utilisateur)
                .Include(c => c.ModeLivraison)
                .Include(c => c.Lignes)
                    .ThenInclude(l => l.Variante)
                        .ThenInclude(v => v.Produit)
                            .ThenInclude(p => p.Images)
                .FirstOrDefaultAsync(c => c.IdCommande == id);

            if (commande == null) return NotFound();

            // Liste des statuts disponibles pour le changement
            ViewBag.Statuts = new List<string> { "EnAttente", "Validee", "EnPreparation", "Expediee", "Livree", "Annulee" };

            return View(commande);
        }

        // POST: Changer le statut d'une commande
        [HttpPost("ChangerStatut")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangerStatut(int id, string nouveauStatut)
        {
            var commande = await _context.Commandes.FindAsync(id);
            if (commande == null) return NotFound();

            var statutsValides = new[] { "EnAttente", "Validee", "EnPreparation", "Expediee", "Livree", "Annulee" };
            if (!statutsValides.Contains(nouveauStatut))
            {
                TempData["ErrorMessage"] = "Statut invalide.";
                return RedirectToAction(nameof(Details), new { id });
            }

            // Prevent direct transition from EnAttente -> Livree: enforce EnPreparation first
            if (nouveauStatut == "Livree" && commande.Statut == "EnAttente")
            {
                commande.Statut = "EnPreparation";
                await _context.SaveChangesAsync();
                TempData["ErrorMessage"] = "Impossible de passer directement de 'EnAttente' à 'Livree'. Le statut a été changé en 'EnPreparation'.";
                return RedirectToAction(nameof(Details), new { id });
            }

            commande.Statut = nouveauStatut;

            // Si annulée, remettre les produits en stock
            if (nouveauStatut == "Annulee")
            {
                var lignes = await _context.LignesCommande
                    .Include(l => l.Variante)
                    .Where(l => l.IdCommande == id)
                    .ToListAsync();

                foreach (var ligne in lignes)
                {
                    ligne.Variante.QuantiteStock += ligne.Quantite;
                }
            }

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Statut changé vers '{commande.Statut}' avec succès.";

            return RedirectToAction(nameof(Details), new { id });
        }

        // POST: Mettre à jour le numéro de suivi
        [HttpPost("MettreAJourSuivi")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MettreAJourSuivi(int id, string numeroSuivi)
        {
            var commande = await _context.Commandes.FindAsync(id);
            if (commande == null) return NotFound();

            commande.NumeroSuivi = numeroSuivi;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Numéro de suivi mis à jour.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // GET: Générer la facture PDF (Réel)
        [HttpGet("Facture/{id}")]
        public async Task<IActionResult> Facture(int id)
        {
            var commande = await _context.Commandes
                .Include(c => c.Utilisateur)
                .Include(c => c.ModeLivraison)
                .Include(c => c.Lignes).ThenInclude(l => l.Variante).ThenInclude(v => v.Produit)
                .FirstOrDefaultAsync(c => c.IdCommande == id);

            if (commande == null) return NotFound();

            var pdfBytes = _pdfService.GenerateFacture(commande);
            return File(pdfBytes, "application/pdf", $"Facture_{commande.IdCommande:D6}.pdf");
        }

        // GET: Générer bordereau de livraison (PDF Réel)
        [HttpGet("Bordereau")]
        public async Task<IActionResult> Bordereau(int id, string nomLivreur = "")
        {
            var commande = await _context.Commandes
                .Include(c => c.Utilisateur)
                .Include(c => c.ModeLivraison)
                .Include(c => c.Lignes).ThenInclude(l => l.Variante).ThenInclude(v => v.Produit)
                .FirstOrDefaultAsync(c => c.IdCommande == id);

            if (commande == null) return NotFound();

            var pdfBytes = _pdfService.GenerateBordereau(commande, nomLivreur);
            return File(pdfBytes, "application/pdf", $"Bordereau_{commande.IdCommande:D6}.pdf");
        }

    }
}
