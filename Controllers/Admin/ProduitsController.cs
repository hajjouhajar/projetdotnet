
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using ECommerceApp.Data;
using ECommerceApp.Models;
using ECommerceApp.ViewModels;
using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ECommerceApp.Controllers.Admin
{
    [Area("Admin")] // ✅ OBLIGATOIRE
    [Authorize(Roles = "Admin")]
    public class ProduitsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ProduitsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string filter = "")
        {
            var query = _context.Produits
                .Include(p => p.Categorie)
                .Include(p => p.Variantes)
                .AsQueryable();

            if (filter == "stock-faible")
            {
                query = query.Where(p => p.Variantes.Any(v => v.QuantiteStock < 10));
            }

            var produits = await query
                .OrderByDescending(p => p.DateCreation)
                .ToListAsync();

            ViewBag.Filter = filter;
            return View(produits);
        }

        public async Task<IActionResult> Create()
        {
            ViewBag.Categories = new SelectList(await _context.Categories.ToListAsync(), "IdCategorie", "Nom");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AdminProduitViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Categories = new SelectList(await _context.Categories.ToListAsync(), "IdCategorie", "Nom");
                return View(model);
            }

            var produit = new Produit
            {
                Nom = model.Nom,
                Description = model.Description,
                PrixBase = model.PrixBase,
                IdCategorie = model.IdCategorie,
                EstMisEnAvant = model.EstMisEnAvant,
                EstSupprime = false,
                DateCreation = DateTime.Now
            };

            _context.Produits.Add(produit);
            await _context.SaveChangesAsync();

            var variante = new VarianteProduit
            {
                IdProduit = produit.IdProduit,
                QuantiteStock = model.QuantiteStock,
                AjustementPrix = 0,
                CodeSKU = $"SKU-{produit.IdProduit}"
            };

            _context.VariantesProduit.Add(variante);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Produit créé avec succès";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            var produit = await _context.Produits
                .Include(p => p.Variantes)
                .Include(p => p.Images)
                .FirstOrDefaultAsync(p => p.IdProduit == id);

            if (produit == null) return NotFound();

            var model = new AdminProduitViewModel
            {
                IdProduit = produit.IdProduit,
                Nom = produit.Nom,
                Description = produit.Description,
                PrixBase = produit.PrixBase,
                IdCategorie = produit.IdCategorie,
                EstMisEnAvant = produit.EstMisEnAvant,
                QuantiteStock = produit.Variantes.FirstOrDefault()?.QuantiteStock ?? 0
            };

            ViewBag.Categories = new SelectList(await _context.Categories.ToListAsync(), "IdCategorie", "Nom");
            return View(produit);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(AdminProduitViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Categories = new SelectList(await _context.Categories.ToListAsync(), "IdCategorie", "Nom");
                return View(model);
            }

            var produit = await _context.Produits
                .Include(p => p.Variantes)
                .FirstOrDefaultAsync(p => p.IdProduit == model.IdProduit);

            if (produit == null) return NotFound();

            produit.Nom = model.Nom;
            produit.Description = model.Description;
            produit.PrixBase = model.PrixBase;
            produit.IdCategorie = model.IdCategorie;
            produit.EstMisEnAvant = model.EstMisEnAvant;

            var variante = produit.Variantes.FirstOrDefault();
            if (variante != null)
                variante.QuantiteStock = model.QuantiteStock;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Produit mis à jour avec succès";
            return RedirectToAction(nameof(Index));
        }
    }
}
