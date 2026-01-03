using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ECommerceApp.Data;
using ECommerceApp.Models;
using ECommerceApp.ViewModels;

namespace ECommerceApp.Controllers
{
    public class ProduitsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ProduitsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Produits
        public async Task<IActionResult> Index(string searchString, int? categoryId, decimal? minPrice, decimal? maxPrice, string brand, bool? inStock)
        {
            var query = _context.Produits
                .Include(p => p.Categorie).ThenInclude(c => c.PromotionCategories).ThenInclude(pc => pc.Promotion)
                .Include(p => p.Images)
                .Include(p => p.Variantes) // Needed for stock check
                .Include(p => p.PromotionProduits).ThenInclude(pp => pp.Promotion)
                .Where(p => !p.EstSupprime)
                .AsQueryable();

            // 1. Filtering
            if (!string.IsNullOrEmpty(searchString))
            {
                query = query.Where(p => p.Nom.Contains(searchString) || p.Description.Contains(searchString));
            }

            if (categoryId.HasValue)
            {
                query = query.Where(p => p.IdCategorie == categoryId || p.Categorie.IdCategorieParent == categoryId);
            }

            if (minPrice.HasValue)
            {
                query = query.Where(p => p.PrixBase >= minPrice.Value);
            }

            if (maxPrice.HasValue)
            {
                query = query.Where(p => p.PrixBase <= maxPrice.Value);
            }

            if (!string.IsNullOrEmpty(brand))
            {
                query = query.Where(p => p.Marque == brand);
            }

            if (inStock == true)
            {
                query = query.Where(p => p.Variantes.Any(v => v.QuantiteStock > 0));
            }

            // 2. Sorting / Featured
            // Featured products first, then by date
            query = query.OrderByDescending(p => p.EstMisEnAvant).ThenByDescending(p => p.DateCreation);

            var produits = await query.ToListAsync();

            // 3. Prepare ViewModel Data
            var allCategories = await _context.Categories.ToListAsync(); // For sidebar
            var allBrands = await _context.Produits.Where(p => !string.IsNullOrEmpty(p.Marque)).Select(p => p.Marque).Distinct().ToListAsync();

            var viewModel = new ProductListViewModel
            {
                Produits = produits,
                Categories = allCategories,
                Marques = allBrands,
                CurrentSearchString = searchString,
                CurrentCategoryId = categoryId,
                CurrentMinPrice = minPrice,
                CurrentMaxPrice = maxPrice,
                CurrentBrand = brand,
                CurrentInStock = inStock ?? false
            };

            return View(viewModel);
        }

        // GET: Produits/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var produit = await _context.Produits
                .Include(p => p.Categorie).ThenInclude(c => c.PromotionCategories).ThenInclude(pc => pc.Promotion)
                .Include(p => p.Images)
                .Include(p => p.Variantes)
                .Include(p => p.Avis)
                .ThenInclude(a => a.Utilisateur)
                .Include(p => p.PromotionProduits).ThenInclude(pp => pp.Promotion)
                .FirstOrDefaultAsync(m => m.IdProduit == id && !m.EstSupprime);

            if (produit == null)
            {
                return NotFound();
            }

            return View(produit);
        }
        
        // Autocomplete Suggestion Action
        [HttpGet]
        public async Task<IActionResult> SearchSuggestions(string term)
        {
            if (string.IsNullOrEmpty(term))
            {
                return Json(new List<string>());
            }

            var suggestions = await _context.Produits
                .Where(p => !p.EstSupprime && p.Nom.Contains(term))
                .Select(p => p.Nom)
                .Take(5)
                .ToListAsync();

            return Json(suggestions);
        }
    }
}
