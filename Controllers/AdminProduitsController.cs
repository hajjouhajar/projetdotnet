using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using ECommerceApp.Data;
using ECommerceApp.Models;
using ECommerceApp.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using System.IO;

namespace ECommerceApp.Controllers
{
    [Authorize(Roles = "Admin")]
    [Route("Admin/Produits")]
    public class AdminProduitsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;

        public AdminProduitsController(ApplicationDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // GET: /Admin/Produits
        [HttpGet("")]
        public async Task<IActionResult> Index()
        {
            var produits = await _context.Produits
                .Include(p => p.Categorie)
                .Include(p => p.Variantes) 
                .Include(p => p.Images)
                .ToListAsync();

            return View(produits);
        }

        // GET: /Admin/Produits/Details/5
        [HttpGet("Details/{id}")]
        public async Task<IActionResult> Details(int id)
        {
            var produit = await _context.Produits
                .Include(p => p.Categorie)
                .Include(p => p.Variantes)
                .Include(p => p.Images)
                .FirstOrDefaultAsync(p => p.IdProduit == id);

            if (produit == null) return NotFound();

            return View(produit);
        }

        // GET: /Admin/Produits/Create
        [HttpGet("Create")]
        public IActionResult Create()
        {
            ViewBag.Categories = new SelectList(_context.Categories, "IdCategorie", "Nom");
            return View();
        }

        // POST: /Admin/Produits/Create
        [HttpPost("Create")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AdminProduitViewModel model, List<IFormFile> images)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Categories = new SelectList(_context.Categories, "IdCategorie", "Nom");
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

            // --- SAVE IMAGES ---
            if (images != null && images.Count > 0)
            {
                string uploadDir = Path.Combine(_env.WebRootPath, "images", "produits");
                if (!Directory.Exists(uploadDir)) Directory.CreateDirectory(uploadDir);

                bool isFirst = true;
                foreach (var img in images)
                {
                    if (img.Length > 0)
                    {
                        string fileName = Guid.NewGuid().ToString() + Path.GetExtension(img.FileName);
                        string filePath = Path.Combine(uploadDir, fileName);

                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            await img.CopyToAsync(stream);
                        }

                        var imageProduit = new ImageProduit
                        {
                            IdProduit = produit.IdProduit,
                            UrlImage = "/images/produits/" + fileName,
                            EstPrincipale = isFirst
                        };
                        _context.ImagesProduit.Add(imageProduit);
                        isFirst = false;
                    }
                }
                await _context.SaveChangesAsync();
            }

            // create variants
            if (model.Variantes != null && model.Variantes.Any())
            {
                foreach (var vModel in model.Variantes)
                {
                    var v = new VarianteProduit
                    {
                        IdProduit = produit.IdProduit,
                        Couleur = vModel.Couleur,
                        Taille = vModel.Taille,
                        CodeSKU = string.IsNullOrEmpty(vModel.CodeSKU) ? $"SKU-{produit.IdProduit}-{Guid.NewGuid().ToString().Substring(0, 4)}" : vModel.CodeSKU,
                        QuantiteStock = vModel.QuantiteStock,
                        AjustementPrix = vModel.AjustementPrix
                    };
                    _context.VariantesProduit.Add(v);
                }
            }
            else
            {
                // Fallback to default variant with global stock
                var variante = new VarianteProduit
                {
                    IdProduit = produit.IdProduit,
                    QuantiteStock = model.QuantiteStock,
                    CodeSKU = $"SKU-{produit.IdProduit}-DEFAULT"
                };
                _context.VariantesProduit.Add(variante);
            }
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // GET: /Admin/Produits/Edit/5
        [HttpGet("Edit/{id}")]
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
                QuantiteStock = produit.Variantes.FirstOrDefault()?.QuantiteStock ?? 0,
                Variantes = produit.Variantes.Select(v => new VarianteViewModel
                {
                    IdVariante = v.IdVariante,
                    Couleur = v.Couleur,
                    Taille = v.Taille,
                    CodeSKU = v.CodeSKU,
                    QuantiteStock = v.QuantiteStock,
                    AjustementPrix = v.AjustementPrix
                }).ToList()
            };

            ViewBag.Categories = new SelectList(_context.Categories, "IdCategorie", "Nom");
            ViewBag.ExistingImages = produit.Images;
            return View(model);
        }

        // POST: /Admin/Produits/Edit/5
        [HttpPost("Edit/{id}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, AdminProduitViewModel model, List<IFormFile> images)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Categories = new SelectList(_context.Categories, "IdCategorie", "Nom");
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

            // sync variants
            if (model.Variantes != null && model.Variantes.Any())
            {
                var existingVariantIds = model.Variantes.Where(v => v.IdVariante > 0).Select(v => v.IdVariante).ToList();
                
                // remove deleted ones
                var toRemove = produit.Variantes.Where(v => !existingVariantIds.Contains(v.IdVariante)).ToList();
                _context.VariantesProduit.RemoveRange(toRemove);

                foreach (var vModel in model.Variantes)
                {
                    if (vModel.IdVariante > 0)
                    {
                        var v = produit.Variantes.FirstOrDefault(v => v.IdVariante == vModel.IdVariante);
                        if (v != null)
                        {
                            v.Couleur = vModel.Couleur;
                            v.Taille = vModel.Taille;
                            v.CodeSKU = vModel.CodeSKU;
                            v.QuantiteStock = vModel.QuantiteStock;
                            v.AjustementPrix = vModel.AjustementPrix;
                        }
                    }
                    else
                    {
                        _context.VariantesProduit.Add(new VarianteProduit
                        {
                            IdProduit = produit.IdProduit,
                            Couleur = vModel.Couleur,
                            Taille = vModel.Taille,
                            CodeSKU = string.IsNullOrEmpty(vModel.CodeSKU) ? $"SKU-{produit.IdProduit}-{Guid.NewGuid().ToString().Substring(0, 4)}" : vModel.CodeSKU,
                            QuantiteStock = vModel.QuantiteStock,
                            AjustementPrix = vModel.AjustementPrix
                        });
                    }
                }
            }
            else
            {
                // If no variants, ensure at least one default or keep current? 
                // User might have cleared them to use global stock.
                if (!produit.Variantes.Any())
                {
                    _context.VariantesProduit.Add(new VarianteProduit
                    {
                        IdProduit = produit.IdProduit,
                        QuantiteStock = model.QuantiteStock,
                        CodeSKU = $"SKU-{produit.IdProduit}-DEFAULT"
                    });
                }
                else
                {
                    // Update the first one with global stock if no list provided
                    var first = produit.Variantes.First();
                    first.QuantiteStock = model.QuantiteStock;
                }
            }

            // --- SAVE NEW IMAGES ---
            if (images != null && images.Count > 0)
            {
                string uploadDir = Path.Combine(_env.WebRootPath, "images", "produits");
                if (!Directory.Exists(uploadDir)) Directory.CreateDirectory(uploadDir);

                foreach (var img in images)
                {
                    if (img.Length > 0)
                    {
                        string fileName = Guid.NewGuid().ToString() + Path.GetExtension(img.FileName);
                        string filePath = Path.Combine(uploadDir, fileName);

                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            await img.CopyToAsync(stream);
                        }

                        var imageProduit = new ImageProduit
                        {
                            IdProduit = produit.IdProduit,
                            UrlImage = "/images/produits/" + fileName,
                            EstPrincipale = false
                        };
                        _context.ImagesProduit.Add(imageProduit);
                    }
                }
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // POST: /Admin/Produits/Delete/5
        [HttpPost("Delete/{id}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var produit = await _context.Produits.FindAsync(id);
            if (produit != null)
            {
                produit.EstSupprime = true;
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Produit supprimé avec succès.";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
