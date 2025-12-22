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
    public class UtilisateursController : Controller
    {
        private readonly ApplicationDbContext _context;

        public UtilisateursController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Admin/Utilisateurs
        public async Task<IActionResult> Index(string role = null)
        {
            var query = _context.Utilisateurs
                .Include(u => u.Commandes)
                .Include(u => u.Adresses)
                .AsQueryable();

            if (!string.IsNullOrEmpty(role))
            {
                query = query.Where(u => u.Role == role);
            }

            var utilisateurs = await query
                .OrderByDescending(u => u.DateCreation)
                .ToListAsync();

            ViewBag.RoleFiltre = role;
            return View(utilisateurs);
        }

        // GET: Admin/Utilisateurs/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var utilisateur = await _context.Utilisateurs
                .Include(u => u.Adresses)
                .Include(u => u.Commandes)
                    .ThenInclude(c => c.Lignes)
                .Include(u => u.Avis)
                    .ThenInclude(a => a.Produit)
                .FirstOrDefaultAsync(u => u.IdUtilisateur == id);

            if (utilisateur == null)
            {
                return NotFound();
            }

            // Calculer des statistiques
            ViewBag.TotalDepense = utilisateur.Commandes
                .Where(c => c.Statut != "Annulee")
                .Sum(c => c.MontantTotal);

            ViewBag.CommandesLivrees = utilisateur.Commandes
                .Count(c => c.Statut == "Livree");

            return View(utilisateur);
        }

        // POST: Admin/Utilisateurs/ToggleActif/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActif(int id)
        {
            var utilisateur = await _context.Utilisateurs.FindAsync(id);
            if (utilisateur == null)
            {
                return NotFound();
            }

            // Ne pas désactiver les admins
            if (utilisateur.Role == "Admin")
            {
                TempData["ErrorMessage"] = "Impossible de désactiver un compte administrateur";
                return RedirectToAction(nameof(Index));
            }

            utilisateur.EstActif = !utilisateur.EstActif;
            await _context.SaveChangesAsync();

            var message = utilisateur.EstActif ? "réactivé" : "désactivé";
            TempData["SuccessMessage"] = $"Compte {message} avec succès";

            return RedirectToAction(nameof(Details), new { id });
        }

        // POST: Admin/Utilisateurs/ChangerRole/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangerRole(int id, string nouveauRole)
        {
            var utilisateur = await _context.Utilisateurs.FindAsync(id);
            if (utilisateur == null)
            {
                return NotFound();
            }

            // Validation des rôles
            var rolesValides = new[] { "Client", "Admin" };
            if (!rolesValides.Contains(nouveauRole))
            {
                TempData["ErrorMessage"] = "Rôle invalide";
                return RedirectToAction(nameof(Details), new { id });
            }

            utilisateur.Role = nouveauRole;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Rôle changé en {nouveauRole}";
            return RedirectToAction(nameof(Details), new { id });
        }

        // GET: Admin/Utilisateurs/Rechercher
        public async Task<IActionResult> Rechercher(string terme)
        {
            if (string.IsNullOrWhiteSpace(terme))
            {
                return RedirectToAction(nameof(Index));
            }

            var utilisateurs = await _context.Utilisateurs
                .Include(u => u.Commandes)
                .Include(u => u.Adresses)
                .Where(u => u.Nom.Contains(terme) ||
                           u.Prenom.Contains(terme) ||
                           u.Email.Contains(terme) ||
                           u.Telephone.Contains(terme))
                .ToListAsync();

            ViewBag.TermeRecherche = terme;
            return View("Index", utilisateurs);
        }

        // GET: Admin/Utilisateurs/Statistiques
        public async Task<IActionResult> Statistiques()
        {
            var thisMonth = new System.DateTime(
                System.DateTime.Now.Year,
                System.DateTime.Now.Month,
                1
            );

            var stats = new
            {
                TotalClients = await _context.Utilisateurs
                    .Where(u => u.Role == "Client")
                    .CountAsync(),

                ClientsActifs = await _context.Utilisateurs
                    .Where(u => u.Role == "Client" && u.EstActif)
                    .CountAsync(),

                ClientsAvecCommandes = await _context.Utilisateurs
                    .Where(u => u.Role == "Client" && u.Commandes.Any())
                    .CountAsync(),

                NouveauxCeMois = await _context.Utilisateurs
                    .Where(u => u.Role == "Client" && u.DateCreation >= thisMonth)
                    .CountAsync(),

                TopClients = await _context.Utilisateurs
                    .Where(u => u.Role == "Client")
                    .Select(u => new
                    {
                        Utilisateur = u,
                        TotalDepense = u.Commandes
                            .Where(c => c.Statut != "Annulee")
                            .Sum(c => (decimal?)c.MontantTotal) ?? 0
                    })
                    .OrderByDescending(x => x.TotalDepense)
                    .Take(10)
                    .ToListAsync()
            };

            return View(stats);
        }

        // POST: Admin/Utilisateurs/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var utilisateur = await _context.Utilisateurs
                .Include(u => u.Commandes)
                .FirstOrDefaultAsync(u => u.IdUtilisateur == id);

            if (utilisateur == null)
            {
                return NotFound();
            }

            // Ne pas supprimer les admins
            if (utilisateur.Role == "Admin")
            {
                TempData["ErrorMessage"] = "Impossible de supprimer un compte administrateur";
                return RedirectToAction(nameof(Index));
            }

            // Ne pas supprimer si l'utilisateur a des commandes
            if (utilisateur.Commandes.Any())
            {
                TempData["ErrorMessage"] = "Impossible de supprimer un utilisateur ayant des commandes. Vous pouvez le désactiver à la place.";
                return RedirectToAction(nameof(Details), new { id });
            }

            _context.Utilisateurs.Remove(utilisateur);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Utilisateur supprimé avec succès";
            return RedirectToAction(nameof(Index));
        }
    }
}