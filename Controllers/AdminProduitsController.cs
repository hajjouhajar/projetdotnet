using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using ECommerceApp.Data;
using ECommerceApp.Models;
using ECommerceApp.ViewModels;

namespace ECommerceApp.Controllers
{
    [Authorize(Roles = "Admin")]
    [Route("Admin/Produits")]
    public class AdminProduitsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminProduitsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Admin/Produits
        [HttpGet("")]
        public async Task<IActionResult> Index()
        {
            var produits = await _context.Produits
                .Include(p => p.Categorie)
                .Include(p => p.Variantes) // include variants so stock can show
                .ToListAsync();

            return View(produits);
        }

        // GET: /Admin/Produits/Create
        [HttpGet("Create")]
        public IActionResult Create()
        {
            ViewBag.Categories = _context.Categories.ToList();
            return View();
        }

        // POST: /Admin/Produits/Create
        [HttpPost("Create")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AdminProduitViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Categories = _context.Categories.ToList();
                return View(model);
            }

            var produit = new Produit
            {
                Nom = model.Nom,
                Description = model.Description,
                PrixBase = model.PrixBase,
                IdCategorie = model.IdCategorie,
                DateCreation = DateTime.Now
            };

            _context.Produits.Add(produit);
            await _context.SaveChangesAsync();

            // create default variant with provided stock
            var variante = new VarianteProduit
            {
                IdProduit = produit.IdProduit,
                QuantiteStock = model.QuantiteStock,
                CodeSKU = $"SKU-{produit.IdProduit}-1"
            };
            _context.VariantesProduit.Add(variante);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // GET: /Admin/Produits/Edit/5
        [HttpGet("Edit/{id}")]
        public async Task<IActionResult> Edit(int id)
        {
            var produit = await _context.Produits
                .Include(p => p.Variantes)
                .FirstOrDefaultAsync(p => p.IdProduit == id);
            if (produit == null) return NotFound();

            var model = new AdminProduitViewModel
            {
                IdProduit = produit.IdProduit,
                Nom = produit.Nom,
                Description = produit.Description,
                PrixBase = produit.PrixBase,
                IdCategorie = produit.IdCategorie,
                QuantiteStock = produit.Variantes.FirstOrDefault()?.QuantiteStock ?? 0
            };

            ViewBag.Categories = _context.Categories.ToList();
            return View(model);
        }

        // POST: /Admin/Produits/Edit/5
        [HttpPost("Edit/{id}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, AdminProduitViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Categories = _context.Categories.ToList();
                return View(model);
            }

            var produit = await _context.Produits
                .Include(p => p.Variantes)
                .FirstOrDefaultAsync(p => p.IdProduit == id);
            if (produit == null) return NotFound();

            produit.Nom = model.Nom;
            produit.Description = model.Description;
            produit.PrixBase = model.PrixBase;
            produit.IdCategorie = model.IdCategorie;

            // update or create primary variant stock
            var variante = produit.Variantes.FirstOrDefault();
            if (variante == null)
            {
                variante = new VarianteProduit
                {
                    IdProduit = produit.IdProduit,
                    QuantiteStock = model.QuantiteStock,
                    CodeSKU = $"SKU-{produit.IdProduit}-1"
                };
                _context.VariantesProduit.Add(variante);
            }
            else
            {
                variante.QuantiteStock = model.QuantiteStock;
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
    }
}
