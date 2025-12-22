using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using ECommerceApp.Data;
using ECommerceApp.Models;
using System.Linq;
using System.Threading.Tasks;

namespace ECommerceApp.Controllers.Admin
{
    [Area("Admin")] // ✅ OBLIGATOIRE pour le routing
    [Authorize(Roles = "Admin")]
    public class CommandesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CommandesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Admin/Commandes
        public async Task<IActionResult> Index(string statut = null)
        {
            var query = _context.Commandes
                .Include(c => c.Utilisateur)
                .Include(c => c.ModeLivraison)
                .Include(c => c.Lignes)
                    .ThenInclude(l => l.Variante)
                        .ThenInclude(v => v.Produit)
                .AsQueryable();

            if (!string.IsNullOrEmpty(statut))
            {
                query = query.Where(c => c.Statut == statut);
            }

            var commandes = await query
                .OrderByDescending(c => c.DateCommande)
                .ToListAsync();

            ViewBag.StatutFiltre = statut;
            return View(commandes);
        }

        // GET: Admin/Commandes/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var commande = await _context.Commandes
                .Include(c => c.Utilisateur)
                    .ThenInclude(u => u.Adresses)
                .Include(c => c.ModeLivraison)
                .Include(c => c.Lignes)
                    .ThenInclude(l => l.Variante)
                        .ThenInclude(v => v.Produit)
                            .ThenInclude(p => p.Images)
                .FirstOrDefaultAsync(c => c.IdCommande == id);

            if (commande == null)
            {
                return NotFound();
            }

            return View(commande);
        }

        // POST: Admin/Commandes/UpdateStatut
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatut(int idCommande, string nouveauStatut)
        {
            var commande = await _context.Commandes.FindAsync(idCommande);
            if (commande == null)
            {
                return NotFound();
            }

            // Validation des transitions de statut
            var statutsValides = new[] { "EnAttente", "Validee", "EnPreparation", "Expediee", "Livree", "Annulee" };
            if (!statutsValides.Contains(nouveauStatut))
            {
                TempData["ErrorMessage"] = "Statut invalide";
                return RedirectToAction(nameof(Details), new { id = idCommande });
            }

            commande.Statut = nouveauStatut;

            // Si expédiée, générer un numéro de suivi si non existant
            if (nouveauStatut == "Expediee" && string.IsNullOrEmpty(commande.NumeroSuivi))
            {
                commande.NumeroSuivi = $"TRK-{System.DateTime.Now:yyyyMMdd}-{idCommande:D6}";
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Statut mis à jour: {nouveauStatut}";
            return RedirectToAction(nameof(Details), new { id = idCommande });
        }

        // GET: Admin/Commandes/ImprimerBordereau/5
        public async Task<IActionResult> ImprimerBordereau(int id)
        {
            var commande = await _context.Commandes
                .Include(c => c.Utilisateur)
                .Include(c => c.ModeLivraison)
                .Include(c => c.Lignes)
                    .ThenInclude(l => l.Variante)
                        .ThenInclude(v => v.Produit)
                .FirstOrDefaultAsync(c => c.IdCommande == id);

            if (commande == null)
            {
                return NotFound();
            }

            return View(commande);
        }

        // GET: Admin/Commandes/Statistiques
        public async Task<IActionResult> Statistiques()
        {
            var today = System.DateTime.Today;
            var thisMonth = new System.DateTime(today.Year, today.Month, 1);
            var lastMonth = thisMonth.AddMonths(-1);

            var stats = new
            {
                CommandesAujourdhui = await _context.Commandes
                    .Where(c => c.DateCommande.Date == today)
                    .CountAsync(),
                CommandesCeMois = await _context.Commandes
                    .Where(c => c.DateCommande >= thisMonth)
                    .CountAsync(),
                VentesCeMois = await _context.Commandes
                    .Where(c => c.DateCommande >= thisMonth && c.Statut != "Annulee")
                    .SumAsync(c => (decimal?)c.MontantTotal) ?? 0,
                VentesMoisDernier = await _context.Commandes
                    .Where(c => c.DateCommande >= lastMonth && c.DateCommande < thisMonth && c.Statut != "Annulee")
                    .SumAsync(c => (decimal?)c.MontantTotal) ?? 0,
                ParStatut = await _context.Commandes
                    .GroupBy(c => c.Statut)
                    .Select(g => new { Statut = g.Key, Nombre = g.Count() })
                    .ToListAsync()
            };

            return View(stats);
        }

        // POST: Admin/Commandes/Delete/5 (Soft delete ou annulation)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var commande = await _context.Commandes.FindAsync(id);
            if (commande == null)
            {
                return NotFound();
            }

            // On ne supprime pas vraiment, on annule la commande
            commande.Statut = "Annulee";
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Commande annulée avec succès";
            return RedirectToAction(nameof(Index));
        }
    }
}using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using ECommerceApp.Data;
using ECommerceApp.Models;
using System.Linq;
using System.Threading.Tasks;

namespace ECommerceApp.Controllers.Admin
{
    [Area("Admin")] // ✅ OBLIGATOIRE pour le routing
    [Authorize(Roles = "Admin")]
    public class CommandesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CommandesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Admin/Commandes
        public async Task<IActionResult> Index(string statut = null)
        {
            var query = _context.Commandes
                .Include(c => c.Utilisateur)
                .Include(c => c.ModeLivraison)
                .Include(c => c.Lignes)
                    .ThenInclude(l => l.Variante)
                        .ThenInclude(v => v.Produit)
                .AsQueryable();

            if (!string.IsNullOrEmpty(statut))
            {
                query = query.Where(c => c.Statut == statut);
            }

            var commandes = await query
                .OrderByDescending(c => c.DateCommande)
                .ToListAsync();

            ViewBag.StatutFiltre = statut;
            return View(commandes);
        }

        // GET: Admin/Commandes/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var commande = await _context.Commandes
                .Include(c => c.Utilisateur)
                    .ThenInclude(u => u.Adresses)
                .Include(c => c.ModeLivraison)
                .Include(c => c.Lignes)
                    .ThenInclude(l => l.Variante)
                        .ThenInclude(v => v.Produit)
                            .ThenInclude(p => p.Images)
                .FirstOrDefaultAsync(c => c.IdCommande == id);

            if (commande == null)
            {
                return NotFound();
            }

            return View(commande);
        }

        // POST: Admin/Commandes/UpdateStatut
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatut(int idCommande, string nouveauStatut)
        {
            var commande = await _context.Commandes.FindAsync(idCommande);
            if (commande == null)
            {
                return NotFound();
            }

            // Validation des transitions de statut
            var statutsValides = new[] { "EnAttente", "Validee", "EnPreparation", "Expediee", "Livree", "Annulee" };
            if (!statutsValides.Contains(nouveauStatut))
            {
                TempData["ErrorMessage"] = "Statut invalide";
                return RedirectToAction(nameof(Details), new { id = idCommande });
            }

            commande.Statut = nouveauStatut;

            // Si expédiée, générer un numéro de suivi si non existant
            if (nouveauStatut == "Expediee" && string.IsNullOrEmpty(commande.NumeroSuivi))
            {
                commande.NumeroSuivi = $"TRK-{System.DateTime.Now:yyyyMMdd}-{idCommande:D6}";
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Statut mis à jour: {nouveauStatut}";
            return RedirectToAction(nameof(Details), new { id = idCommande });
        }

        // GET: Admin/Commandes/ImprimerBordereau/5
        public async Task<IActionResult> ImprimerBordereau(int id)
        {
            var commande = await _context.Commandes
                .Include(c => c.Utilisateur)
                .Include(c => c.ModeLivraison)
                .Include(c => c.Lignes)
                    .ThenInclude(l => l.Variante)
                        .ThenInclude(v => v.Produit)
                .FirstOrDefaultAsync(c => c.IdCommande == id);

            if (commande == null)
            {
                return NotFound();
            }

            return View(commande);
        }

        // GET: Admin/Commandes/Statistiques
        public async Task<IActionResult> Statistiques()
        {
            var today = System.DateTime.Today;
            var thisMonth = new System.DateTime(today.Year, today.Month, 1);
            var lastMonth = thisMonth.AddMonths(-1);

            var stats = new
            {
                CommandesAujourdhui = await _context.Commandes
                    .Where(c => c.DateCommande.Date == today)
                    .CountAsync(),
                CommandesCeMois = await _context.Commandes
                    .Where(c => c.DateCommande >= thisMonth)
                    .CountAsync(),
                VentesCeMois = await _context.Commandes
                    .Where(c => c.DateCommande >= thisMonth && c.Statut != "Annulee")
                    .SumAsync(c => (decimal?)c.MontantTotal) ?? 0,
                VentesMoisDernier = await _context.Commandes
                    .Where(c => c.DateCommande >= lastMonth && c.DateCommande < thisMonth && c.Statut != "Annulee")
                    .SumAsync(c => (decimal?)c.MontantTotal) ?? 0,
                ParStatut = await _context.Commandes
                    .GroupBy(c => c.Statut)
                    .Select(g => new { Statut = g.Key, Nombre = g.Count() })
                    .ToListAsync()
            };

            return View(stats);
        }

        // POST: Admin/Commandes/Delete/5 (Soft delete ou annulation)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var commande = await _context.Commandes.FindAsync(id);
            if (commande == null)
            {
                return NotFound();
            }

            // On ne supprime pas vraiment, on annule la commande
            commande.Statut = "Annulee";
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Commande annulée avec succès";
            return RedirectToAction(nameof(Index));
        }
    }
}