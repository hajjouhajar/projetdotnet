using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using ECommerceApp.Data;
using ECommerceApp.Models;
using System;
using System.Linq;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace ECommerceApp.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class UtilisateursController : Controller
    {
        private readonly ApplicationDbContext _context;

        public UtilisateursController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Admin/Utilisateurs
        [HttpGet]
        public async Task<IActionResult> Index(string role = "", string search = "", int page = 1, int pageSize = 20)
        {
            var query = _context.Utilisateurs.AsQueryable();

            if (!string.IsNullOrEmpty(role) && role != "Tous")
            {
                query = query.Where(u => u.Role == role);
            }

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(u =>
                    u.Nom.Contains(search) ||
                    u.Prenom.Contains(search) ||
                    u.Email.Contains(search));
            }

            var totalItems = await query.CountAsync();
            var utilisateurs = await query
                .OrderByDescending(u => u.DateCreation)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.Role = role;
            ViewBag.Search = search;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize);

            ViewBag.TotalClients = await _context.Utilisateurs.CountAsync(u => u.Role == "Client");
            ViewBag.TotalAdmins = await _context.Utilisateurs.CountAsync(u => u.Role == "Admin");
            ViewBag.UtilisateursActifs = await _context.Utilisateurs.CountAsync(u => u.EstActif);

            return View(utilisateurs);
        }

        // GET: Admin/Utilisateurs/Details/5
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var utilisateur = await _context.Utilisateurs
                .Include(u => u.Adresses)
                .Include(u => u.Avis)
                .Include(u => u.Commandes)
                    .ThenInclude(c => c.Lignes)
                        .ThenInclude(l => l.Variante)
                            .ThenInclude(v => v.Produit)
                                .ThenInclude(p => p.Images)
                .FirstOrDefaultAsync(u => u.IdUtilisateur == id);

            if (utilisateur == null)
            {
                return NotFound();
            }

            ViewBag.NombreCommandes = utilisateur.Commandes?.Count ?? 0;
            ViewBag.MontantTotalAchats = utilisateur.Commandes?
                .Where(c => c.Statut != "Annulee")
                .Sum(c => (decimal?)c.MontantTotal) ?? 0m;
            ViewBag.DerniereCommande = utilisateur.Commandes?
                .OrderByDescending(c => c.DateCommande)
                .FirstOrDefault()?.DateCommande;

            return View(utilisateur);
        }

        // GET: Admin/Utilisateurs/Create
        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        // POST: Admin/Utilisateurs/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Utilisateur model)
        {
            // Enlever les erreurs de validation pour les champs non requis
            ModelState.Remove("MotDePasseHache");
            ModelState.Remove("SelMotDePasse");
            ModelState.Remove("DateCreation");

            if (!ModelState.IsValid)
            {
                foreach (var error in ModelState.Values.SelectMany(v => v.Errors))
                {
                    Console.WriteLine($"Erreur validation: {error.ErrorMessage}");
                }
                return View(model);
            }

            try
            {
                var salt = GenerateSalt();
                model.SelMotDePasse = salt;
                model.MotDePasseHache = HashPassword("Password123", salt);
                model.Role = string.IsNullOrEmpty(model.Role) ? "Client" : model.Role;
                model.EstActif = true;
                model.DateCreation = DateTime.Now;

                _context.Utilisateurs.Add(model);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Utilisateur {model.Prenom} {model.Nom} créé avec succès.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Erreur lors de la création: {ex.Message}";
                return View(model);
            }
        }

        // POST: Admin/Utilisateurs/ChangerStatut/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangerStatut(int id)
        {
            var utilisateur = await _context.Utilisateurs.FindAsync(id);
            if (utilisateur == null)
            {
                return NotFound();
            }

            var currentUserIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (currentUserIdClaim != null &&
                int.TryParse(currentUserIdClaim.Value, out var currentUserId) &&
                utilisateur.IdUtilisateur == currentUserId)
            {
                TempData["ErrorMessage"] = "Vous ne pouvez pas désactiver votre propre compte.";
                return RedirectToAction(nameof(Details), new { id });
            }

            utilisateur.EstActif = !utilisateur.EstActif;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = utilisateur.EstActif
                ? "Compte réactivé avec succès."
                : "Compte désactivé avec succès.";
            return RedirectToAction(nameof(Index));
        }

        // POST: Admin/Utilisateurs/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var utilisateur = await _context.Utilisateurs.FindAsync(id);
            if (utilisateur == null)
            {
                return NotFound();
            }

            _context.Utilisateurs.Remove(utilisateur);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Utilisateur supprimé.";
            return RedirectToAction(nameof(Index));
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

            if (nouveauRole != "Admin" && nouveauRole != "Client")
            {
                TempData["ErrorMessage"] = "Rôle invalide.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var currentUserIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (currentUserIdClaim != null &&
                int.TryParse(currentUserIdClaim.Value, out var currentUserId) &&
                utilisateur.IdUtilisateur == currentUserId)
            {
                TempData["ErrorMessage"] = "Vous ne pouvez pas modifier votre propre rôle.";
                return RedirectToAction(nameof(Details), new { id });
            }

            utilisateur.Role = nouveauRole;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Rôle changé vers '{nouveauRole}' avec succès.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // Méthodes privées d'aide
        private string GenerateSalt()
        {
            byte[] saltBytes = new byte[32];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(saltBytes);
            }
            return Convert.ToBase64String(saltBytes);
        }

        private string HashPassword(string password, string salt)
        {
            using (var sha256 = SHA256.Create())
            {
                var saltedPassword = password + salt;
                byte[] saltedPasswordBytes = Encoding.UTF8.GetBytes(saltedPassword);
                byte[] hashBytes = sha256.ComputeHash(saltedPasswordBytes);
                return Convert.ToBase64String(hashBytes);
            }
        }
    }
}