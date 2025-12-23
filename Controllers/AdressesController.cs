using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ECommerceApp.Data;
using ECommerceApp.Models;
using ECommerceApp.ViewModels;
using System.Security.Claims;
using System.Linq;
using System.Threading.Tasks;

namespace ECommerceApp.Controllers
{
    [Authorize]
    public class AdressesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdressesController(ApplicationDbContext context)
        {
            _context = context;
        }

        private int GetUserId()
        {
            var claim = User.FindFirst(ClaimTypes.NameIdentifier);
            return claim == null ? 0 : int.Parse(claim.Value);
        }

        // GET: Mes adresses
        public async Task<IActionResult> Index()
        {
            var userId = GetUserId();
            var adresses = await _context.Adresses
                .Where(a => a.IdUtilisateur == userId)
                .OrderByDescending(a => a.EstDefaut)
                .ThenByDescending(a => a.IdAdresse)
                .ToListAsync();

            ViewBag.CartCount = await GetCartCount();
            return View(adresses);
        }

        // GET: Ajouter une adresse
        public IActionResult Create()
        {
            return View(new AdresseViewModel());
        }

        // POST: Ajouter une adresse
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AdresseViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var userId = GetUserId();

            // Si c'est l'adresse par défaut, retirer le flag des autres
            if (model.EstDefaut)
            {
                var autresAdresses = await _context.Adresses
                    .Where(a => a.IdUtilisateur == userId)
                    .ToListAsync();

                foreach (var adresse in autresAdresses)
                {
                    adresse.EstDefaut = false;
                }
            }

            var nouvelleAdresse = new Adresse
            {
                IdUtilisateur = userId,
                Rue = model.Rue,
                Ville = model.Ville,
                CodePostal = model.CodePostal,
                Pays = model.Pays ?? "Maroc",
                EstDefaut = model.EstDefaut
            };

            _context.Adresses.Add(nouvelleAdresse);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Adresse ajoutée avec succès.";
            return RedirectToAction(nameof(Index));
        }

        // GET: Modifier une adresse
        public async Task<IActionResult> Edit(int id)
        {
            var userId = GetUserId();
            var adresse = await _context.Adresses
                .FirstOrDefaultAsync(a => a.IdAdresse == id && a.IdUtilisateur == userId);

            if (adresse == null) return NotFound();

            var model = new AdresseViewModel
            {
                Rue = adresse.Rue,
                Ville = adresse.Ville,
                CodePostal = adresse.CodePostal,
                Pays = adresse.Pays,
                EstDefaut = adresse.EstDefaut
            };

            return View(model);
        }

        // POST: Modifier une adresse
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, AdresseViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var userId = GetUserId();
            var adresse = await _context.Adresses
                .FirstOrDefaultAsync(a => a.IdAdresse == id && a.IdUtilisateur == userId);

            if (adresse == null) return NotFound();

            // Si défini comme défaut, retirer le flag des autres
            if (model.EstDefaut && !adresse.EstDefaut)
            {
                var autresAdresses = await _context.Adresses
                    .Where(a => a.IdUtilisateur == userId && a.IdAdresse != id)
                    .ToListAsync();

                foreach (var a in autresAdresses)
                {
                    a.EstDefaut = false;
                }
            }

            adresse.Rue = model.Rue;
            adresse.Ville = model.Ville;
            adresse.CodePostal = model.CodePostal;
            adresse.Pays = model.Pays ?? "Maroc";
            adresse.EstDefaut = model.EstDefaut;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Adresse modifiée avec succès.";
            return RedirectToAction(nameof(Index));
        }

        // POST: Supprimer une adresse
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = GetUserId();
            var adresse = await _context.Adresses
                .FirstOrDefaultAsync(a => a.IdAdresse == id && a.IdUtilisateur == userId);

            if (adresse == null) return NotFound();

            _context.Adresses.Remove(adresse);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Adresse supprimée avec succès.";
            return RedirectToAction(nameof(Index));
        }

        // POST: Définir comme adresse par défaut
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetDefault(int id)
        {
            var userId = GetUserId();
            var adresse = await _context.Adresses
                .FirstOrDefaultAsync(a => a.IdAdresse == id && a.IdUtilisateur == userId);

            if (adresse == null) return NotFound();

            // Retirer le flag défaut de toutes les autres adresses
            var autresAdresses = await _context.Adresses
                .Where(a => a.IdUtilisateur == userId)
                .ToListAsync();

            foreach (var a in autresAdresses)
            {
                a.EstDefaut = (a.IdAdresse == id);
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Adresse par défaut mise à jour.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<int> GetCartCount()
        {
            var userId = GetUserId();
            if (userId > 0)
            {
                var panier = await _context.Paniers
                    .Include(p => p.Articles)
                    .FirstOrDefaultAsync(p => p.IdUtilisateur == userId);

                return panier?.Articles.Sum(a => a.Quantite) ?? 0;
            }
            return 0;
        }
    }
}