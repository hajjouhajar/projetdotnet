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
    public class CategoriesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CategoriesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Admin/Categories
        public async Task<IActionResult> Index()
        {
            var categories = await _context.Categories
                .Include(c => c.CategorieParent)
                .Include(c => c.Produits)
                .OrderBy(c => c.Nom)
                .ToListAsync();

            return View(categories);
        }

        // GET: Admin/Categories/Create
        public async Task<IActionResult> Create()
        {
            ViewBag.CategoriesParent = await _context.Categories
                .Where(c => c.IdCategorieParent == null)
                .ToListAsync();
            return View();
        }

        // POST: Admin/Categories/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Categorie categorie)
        {
            if (ModelState.IsValid)
            {
                _context.Categories.Add(categorie);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Catégorie créée avec succès";
                return RedirectToAction(nameof(Index));
            }

            ViewBag.CategoriesParent = await _context.Categories
                .Where(c => c.IdCategorieParent == null)
                .ToListAsync();
            return View(categorie);
        }

        // GET: Admin/Categories/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var categorie = await _context.Categories.FindAsync(id);
            if (categorie == null)
            {
                return NotFound();
            }

            ViewBag.CategoriesParent = await _context.Categories
                .Where(c => c.IdCategorieParent == null && c.IdCategorie != id)
                .ToListAsync();

            return View(categorie);
        }

        // POST: Admin/Categories/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Categorie categorie)
        {
            if (id != categorie.IdCategorie)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(categorie);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Catégorie modifiée avec succès";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!await CategorieExists(categorie.IdCategorie))
                    {
                        return NotFound();
                    }
                    throw;
                }
            }

            ViewBag.CategoriesParent = await _context.Categories
                .Where(c => c.IdCategorieParent == null && c.IdCategorie != id)
                .ToListAsync();

            return View(categorie);
        }

        // POST: Admin/Categories/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var categorie = await _context.Categories
                .Include(c => c.Produits)
                .Include(c => c.SousCategories)
                .FirstOrDefaultAsync(c => c.IdCategorie == id);

            if (categorie == null)
            {
                return NotFound();
            }

            // Vérifier s'il y a des produits ou sous-catégories
            if (categorie.Produits.Any() || categorie.SousCategories.Any())
            {
                TempData["ErrorMessage"] = "Impossible de supprimer: cette catégorie contient des produits ou des sous-catégories";
                return RedirectToAction(nameof(Index));
            }

            _context.Categories.Remove(categorie);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Catégorie supprimée avec succès";
            return RedirectToAction(nameof(Index));
        }

        // GET: Admin/Categories/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var categorie = await _context.Categories
                .Include(c => c.CategorieParent)
                .Include(c => c.SousCategories)
                .Include(c => c.Produits)
                    .ThenInclude(p => p.Images)
                .FirstOrDefaultAsync(c => c.IdCategorie == id);

            if (categorie == null)
            {
                return NotFound();
            }

            return View(categorie);
        }

        private async Task<bool> CategorieExists(int id)
        {
            return await _context.Categories.AnyAsync(c => c.IdCategorie == id);
        }
    }
}