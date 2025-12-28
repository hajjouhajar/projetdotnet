using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ECommerceApp.Data;
using ECommerceApp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using System.IO;
using Microsoft.AspNetCore.Http;

namespace ECommerceApp.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class ProduitsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;

        public ProduitsController(ApplicationDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // GET: Admin/Produits
        public async Task<IActionResult> Index()
        {
            var products = await _context.Produits
                .Include(p => p.Categorie)
                .Include(p => p.Images)
                .Include(p => p.Variantes)
                .OrderByDescending(p => p.DateCreation)
                .ToListAsync();
            return View(products);
        }

        // GET: Admin/Produits/Create
        public async Task<IActionResult> Create()
        {
            // --- CORRECTION ICI ---
            // On utilise "new SelectList" pour convertir la liste en options <option>
            // Argument 1 : La liste des données
            // Argument 2 : La valeur à envoyer (IdCategorie)
            // Argument 3 : Le texte à afficher (Nom)
            ViewBag.Categories = new SelectList(_context.Categories, "IdCategorie", "Nom");

            return View();
        }

        // POST: Admin/Produits/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Produit produit, List<IFormFile> images, int stock)
        {
            // On ignore la validation pour ces champs gérés manuellement
            ModelState.Remove("Categorie");
            ModelState.Remove("Images");
            ModelState.Remove("Variantes");

            if (ModelState.IsValid)
            {
                _context.Add(produit);
                await _context.SaveChangesAsync();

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

                // --- AJOUT DU STOCK ---
                var variante = new VarianteProduit
                {
                    IdProduit = produit.IdProduit,
                    QuantiteStock = stock,
                    CodeSKU = "PROD-" + produit.IdProduit
                };
                _context.VariantesProduit.Add(variante);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Produit créé avec succès !";
                return RedirectToAction(nameof(Index));
            }

            // --- CORRECTION ICI AUSSI (En cas d'erreur de formulaire) ---
            ViewBag.Categories = new SelectList(_context.Categories, "IdCategorie", "Nom", produit.IdCategorie);
            return View(produit);
        }

        // GET: Admin/Produits/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var produit = await _context.Produits
                .Include(p => p.Images)
                .Include(p => p.Variantes)
                .FirstOrDefaultAsync(p => p.IdProduit == id);

            if (produit == null) return NotFound();

            ViewBag.Stock = produit.Variantes.FirstOrDefault()?.QuantiteStock ?? 0;

            // --- CORRECTION ICI ---
            ViewBag.Categories = new SelectList(_context.Categories, "IdCategorie", "Nom", produit.IdCategorie);
            return View(produit);
        }

        // POST: Admin/Produits/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Produit produit, List<IFormFile> images, int stock)
        {
            if (id != produit.IdProduit) return NotFound();

            ModelState.Remove("Categorie");
            ModelState.Remove("Images");
            ModelState.Remove("Variantes");

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(produit);
                    await _context.SaveChangesAsync();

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
                        await _context.SaveChangesAsync();
                    }

                    // --- MISE À JOUR DU STOCK ---
                    var variante = await _context.VariantesProduit.FirstOrDefaultAsync(v => v.IdProduit == produit.IdProduit);
                    if (variante == null)
                    {
                        variante = new VarianteProduit
                        {
                            IdProduit = produit.IdProduit,
                            QuantiteStock = stock,
                            CodeSKU = "PROD-" + produit.IdProduit
                        };
                        _context.VariantesProduit.Add(variante);
                    }
                    else
                    {
                        variante.QuantiteStock = stock;
                    }
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Produit modifié avec succès !";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Produits.Any(e => e.IdProduit == id)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }

            // --- CORRECTION ICI AUSSI ---
            ViewBag.Categories = new SelectList(_context.Categories, "IdCategorie", "Nom", produit.IdCategorie);
            return View(produit);
        }

        // GET: Admin/Produits/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var produit = await _context.Produits
                .Include(p => p.Categorie)
                .FirstOrDefaultAsync(m => m.IdProduit == id);
            if (produit == null) return NotFound();

            return View(produit);
        }

        // POST: Admin/Produits/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var produit = await _context.Produits.FindAsync(id);
            if (produit != null)
            {
                _context.Produits.Remove(produit);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Produit supprimé !";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}