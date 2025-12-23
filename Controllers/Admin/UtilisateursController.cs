using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using ECommerceApp.Data;
using ECommerceApp.Models;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace ECommerceApp.Controllers.Admin
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    [Route("Admin/Utilisateurs")]
    public class UtilisateursController : Controller
    {
        private readonly ApplicationDbContext _context;

        public UtilisateursController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Liste des utilisateurs
        [HttpGet("")]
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
            ViewBag.TotalPages = (int)System.Math.Ceiling(totalItems / (double)pageSize);

            // Statistiques
            ViewBag.TotalClients = await _context.Utilisateurs.CountAsync(u => u.Role == "Client");
            ViewBag.TotalAdmins = await _context.Utilisateurs.CountAsync(u => u.Role == "Admin");
            ViewBag.UtilisateursActifs = await _context.Utilisateurs.CountAsync(u => u.EstActif);

            return View(utilisateurs);
        }

        // GET: Détails d'un utilisateur
        [HttpGet("Details/{id}")]
        public async Task<IActionResult> Details(int id)
        {
            var utilisateur = await _context.Utilisateurs
                .Include(u => u.Adresses)
                .Include(u => u.Commandes)
                    .ThenInclude(c => c.Lignes)
                .FirstOrDefaultAsync(u => u.IdUtilisateur == id);

            if (utilisateur == null) return NotFound();

            // Statistiques de l'utilisateur
            ViewBag.NombreCommandes = utilisateur.Commandes.Count;
            ViewBag.MontantTotalAchats = utilisateur.Commandes
                .Where(c => c.Statut != "Annulee")
                .Sum(c => c.MontantTotal);
            ViewBag.DerniereCommande = utilisateur.Commandes
                .OrderByDescending(c => c.DateCommande)
                .FirstOrDefault()?.DateCommande;

            return View(utilisateur);
        }

        // GET: Create user form
        [HttpGet("Create")]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost("Create")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Utilisateur model)
        {
            if (!ModelState.IsValid) return View(model);

            // set default password (should be changed later)
            var salt = GenerateSalt();
            model.SelMotDePasse = salt;
            model.MotDePasseHache = HashPassword("Password123", salt);
            model.Role = model.Role ?? "Client";
            model.EstActif = true;
            model.DateCreation = System.DateTime.Now;

            _context.Utilisateurs.Add(model);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Utilisateur créé avec succès.";
            return RedirectToAction(nameof(Index));
        }

        // POST: Désactiver/Réactiver un compte
        [HttpPost("ChangerStatut/{id}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangerStatut(int id)
        {
            var utilisateur = await _context.Utilisateurs.FindAsync(id);
            if (utilisateur == null) return NotFound();

            // Empêcher de désactiver son propre compte
            var currentUserId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier).Value);
            if (utilisateur.IdUtilisateur == currentUserId)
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

        // POST: Supprimer utilisateur
        [HttpPost("Delete/{id}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var utilisateur = await _context.Utilisateurs.FindAsync(id);
            if (utilisateur == null) return NotFound();

            _context.Utilisateurs.Remove(utilisateur);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Utilisateur supprimé.";
            return RedirectToAction(nameof(Index));
        }

        // POST: Changer le rôle d'un utilisateur
        [HttpPost("ChangerRole/{id}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangerRole(int id, string nouveauRole)
        {
            var utilisateur = await _context.Utilisateurs.FindAsync(id);
            if (utilisateur == null) return NotFound();

            if (nouveauRole != "Admin" && nouveauRole != "Client")
            {
                TempData["ErrorMessage"] = "Rôle invalide.";
                return RedirectToAction(nameof(Details), new { id });
            }

            // Empêcher de changer son propre rôle
            var currentUserId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier).Value);
            if (utilisateur.IdUtilisateur == currentUserId)
            {
                TempData["ErrorMessage"] = "Vous ne pouvez pas modifier votre propre rôle.";
                return RedirectToAction(nameof(Details), new { id });
            }

            utilisateur.Role = nouveauRole;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Rôle changé vers '{nouveauRole}' avec succès.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // Helper methods
        private string GenerateSalt()
        {
            byte[] saltBytes = new byte[32];
            using (var rng = System.Security.Cryptography.RandomNumberGenerator.Create())
            {
                rng.GetBytes(saltBytes);
            }
            return System.Convert.ToBase64String(saltBytes);
        }

        private string HashPassword(string password, string salt)
        {
            using (var sha256 = System.Security.Cryptography.SHA256.Create())
            {
                var saltedPassword = password + salt;
                byte[] saltedPasswordBytes = System.Text.Encoding.UTF8.GetBytes(saltedPassword);
                byte[] hashBytes = sha256.ComputeHash(saltedPasswordBytes);
                return System.Convert.ToBase64String(hashBytes);
            }
        }
    }
}