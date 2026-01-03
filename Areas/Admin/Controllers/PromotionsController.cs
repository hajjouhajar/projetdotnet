using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ECommerceApp.Data;
using ECommerceApp.Models;

namespace ECommerceApp.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class PromotionsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public PromotionsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Admin/Promotions
        public async Task<IActionResult> Index()
        {
            return View(await _context.Promotions.ToListAsync());
        }

        // GET: Admin/Promotions/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var promotion = await _context.Promotions
                .Include(p => p.PromotionProduits).ThenInclude(pp => pp.Produit)
                .Include(p => p.PromotionCategories).ThenInclude(pc => pc.Categorie)
                .FirstOrDefaultAsync(m => m.IdPromotion == id);

            if (promotion == null) return NotFound();

            return View(promotion);
        }

        // GET: Admin/Promotions/Create
        public IActionResult Create()
        {
            ViewData["Produits"] = new MultiSelectList(_context.Produits, "IdProduit", "Nom");
            ViewData["Categories"] = new MultiSelectList(_context.Categories, "IdCategorie", "Nom");
            return View();
        }

        // POST: Admin/Promotions/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Promotion promotion, int[] productIds, int[] categoryIds)
        {
            if (ModelState.IsValid)
            {
                // Validation logique
                if (promotion.DateFin < promotion.DateDebut)
                {
                    ModelState.AddModelError("DateFin", "La date de fin doit être postérieure à la date de début.");
                }

                if (ModelState.IsValid)
                {
                    _context.Add(promotion);
                    await _context.SaveChangesAsync();

                    // Handle Products
                    if (productIds != null)
                    {
                        foreach (var pid in productIds)
                        {
                            _context.PromotionProduits.Add(new PromotionProduit { IdPromotion = promotion.IdPromotion, IdProduit = pid });
                        }
                    }

                    // Handle Categories
                    if (categoryIds != null)
                    {
                        foreach (var cid in categoryIds)
                        {
                            _context.PromotionCategories.Add(new PromotionCategorie { IdPromotion = promotion.IdPromotion, IdCategorie = cid });
                        }
                    }

                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Index));
                }
            }

            ViewData["Produits"] = new MultiSelectList(_context.Produits, "IdProduit", "Nom", productIds);
            ViewData["Categories"] = new MultiSelectList(_context.Categories, "IdCategorie", "Nom", categoryIds);
            return View(promotion);
        }

        // GET: Admin/Promotions/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var promotion = await _context.Promotions
                .Include(p => p.PromotionProduits)
                .Include(p => p.PromotionCategories)
                .FirstOrDefaultAsync(m => m.IdPromotion == id);

            if (promotion == null) return NotFound();

            var selectedProductIds = promotion.PromotionProduits.Select(pp => pp.IdProduit).ToArray();
            var selectedCategoryIds = promotion.PromotionCategories.Select(pc => pc.IdCategorie).ToArray();

            ViewData["Produits"] = new MultiSelectList(_context.Produits, "IdProduit", "Nom", selectedProductIds);
            ViewData["Categories"] = new MultiSelectList(_context.Categories, "IdCategorie", "Nom", selectedCategoryIds);
            return View(promotion);
        }

        // POST: Admin/Promotions/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Promotion promotion, int[] productIds, int[] categoryIds)
        {
            if (id != promotion.IdPromotion) return NotFound();

            if (ModelState.IsValid)
            {
                if (promotion.DateFin < promotion.DateDebut)
                {
                    ModelState.AddModelError("DateFin", "La date de fin doit être postérieure à la date de début.");
                }

                if (ModelState.IsValid)
                {
                    try
                    {
                        _context.Update(promotion);

                        // Update Relationships
                        // 1. Remove existing
                        var existingProduits = _context.PromotionProduits.Where(pp => pp.IdPromotion == id);
                        _context.PromotionProduits.RemoveRange(existingProduits);

                        var existingCategories = _context.PromotionCategories.Where(pc => pc.IdPromotion == id);
                        _context.PromotionCategories.RemoveRange(existingCategories);

                        // 2. Add new
                        if (productIds != null)
                        {
                            foreach (var pid in productIds)
                            {
                                _context.PromotionProduits.Add(new PromotionProduit { IdPromotion = id, IdProduit = pid });
                            }
                        }

                        if (categoryIds != null)
                        {
                            foreach (var cid in categoryIds)
                            {
                                _context.PromotionCategories.Add(new PromotionCategorie { IdPromotion = id, IdCategorie = cid });
                            }
                        }

                        await _context.SaveChangesAsync();
                    }
                    catch (DbUpdateConcurrencyException)
                    {
                        if (!PromotionExists(promotion.IdPromotion)) return NotFound();
                        else throw;
                    }
                    return RedirectToAction(nameof(Index));
                }
            }

            ViewData["Produits"] = new MultiSelectList(_context.Produits, "IdProduit", "Nom", productIds);
            ViewData["Categories"] = new MultiSelectList(_context.Categories, "IdCategorie", "Nom", categoryIds);
            return View(promotion);
        }

        // GET: Admin/Promotions/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var promotion = await _context.Promotions
                .FirstOrDefaultAsync(m => m.IdPromotion == id);
            if (promotion == null) return NotFound();

            return View(promotion);
        }

        // POST: Admin/Promotions/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var promotion = await _context.Promotions.FindAsync(id);
            if (promotion != null)
            {
                _context.Promotions.Remove(promotion);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        private bool PromotionExists(int id)
        {
            return _context.Promotions.Any(e => e.IdPromotion == id);
        }
    }
}
