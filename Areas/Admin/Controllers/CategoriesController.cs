using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using ECommerceApp.Data;
using ECommerceApp.Models;
using System.Threading.Tasks;
using System.Linq;
using Microsoft.AspNetCore.Http;
using System.IO;
using Microsoft.Extensions.Logging;
using System;

namespace ECommerceApp.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class CategoriesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<CategoriesController> _logger;

        public CategoriesController(
            ApplicationDbContext context,
            IWebHostEnvironment env,
            ILogger<CategoriesController> logger)
        {
            _context = context;
            _env = env;
            _logger = logger;
        }

        // GET: Admin/Categories
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var categories = await _context.Categories
                .Include(c => c.CategorieParent)
                .OrderBy(c => c.Nom)
                .ToListAsync();

            return View(categories);
        }

        // GET: Admin/Categories/Create
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            // Charger toutes les catégories pour permettre de choisir n'importe quelle catégorie existante comme parent
            ViewBag.Categories = await _context.Categories
                .OrderBy(c => c.Nom)
                .ToListAsync();

            return View(new Categorie());
        }

        // POST: Admin/Categories/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string Nom, string Description, int? IdCategorieParent, IFormFile imageFile)
        {
            // Defensive: log received form keys
            _logger.LogInformation("=== CREATE CATEGORIE POST ===");
            _logger.LogInformation($"Form Nom: {Nom}");
            _logger.LogInformation($"Form Description: {Description}");
            _logger.LogInformation($"Form IdCategorieParent: {IdCategorieParent}");
            _logger.LogInformation($"Image: {imageFile?.FileName ?? "Aucune"}");

            // Validate required fields manually since we're using primitive parameters
            if (string.IsNullOrWhiteSpace(Nom))
            {
                ModelState.AddModelError("Nom", "Le champ Nom est requis.");
            }

            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
                var errorMsg = string.Join(", ", errors);
                TempData["ErrorMessage"] = "Validation: " + errorMsg;

                try
                {
                    System.IO.File.AppendAllText("debug_log.txt", DateTime.Now + " - Validation Error: " + errorMsg + Environment.NewLine);
                    foreach (var key in ModelState.Keys)
                    {
                        var errs = ModelState[key].Errors;
                        foreach (var err in errs)
                        {
                            System.IO.File.AppendAllText("debug_log.txt", $"Key: {key}, Error: {err.ErrorMessage}" + Environment.NewLine);
                        }
                    }

                    if (Request.HasFormContentType)
                    {
                        foreach (var kv in Request.Form)
                        {
                            System.IO.File.AppendAllText("debug_log.txt", $"Form Key: {kv.Key}, Value: {kv.Value}" + Environment.NewLine);
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Impossible d'écrire le fichier debug_log.txt");
                }

                ViewBag.Categories = await _context.Categories
                    .OrderBy(c => c.Nom)
                    .ToListAsync();

                // Recreate a Categorie model to preserve entered values in the view
                var vm = new Categorie
                {
                    Nom = Nom ?? string.Empty,
                    Description = Description ?? string.Empty,
                    IdCategorieParent = IdCategorieParent
                };

                return View(vm);
            }

            string urlImage = string.Empty;

            // Gestion de l'upload d'image (même logique que avant)
            if (imageFile != null && imageFile.Length > 0)
            {
                try
                {
                    var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
                    var extension = Path.GetExtension(imageFile.FileName).ToLowerInvariant();

                    if (!allowedExtensions.Contains(extension))
                    {
                        TempData["ErrorMessage"] = "Format d'image non supporté. Utilisez JPG, PNG, GIF ou WebP.";
                        ViewBag.Categories = await _context.Categories
                            .OrderBy(c => c.Nom)
                            .ToListAsync();
                        var vmErr = new Categorie { Nom = Nom ?? string.Empty, Description = Description ?? string.Empty, IdCategorieParent = IdCategorieParent };
                        return View(vmErr);
                    }

                    var uploadsDir = Path.Combine(_env.WebRootPath, "images", "categories");
                    Directory.CreateDirectory(uploadsDir);

                    var fileName = $"{Guid.NewGuid()}{extension}";
                    var filePath = Path.Combine(uploadsDir, fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await imageFile.CopyToAsync(stream);
                    }

                    urlImage = $"/images/categories/{fileName}";
                    _logger.LogInformation($"Image sauvegardée: {urlImage}");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erreur lors de l'upload de l'image");
                    TempData["ErrorMessage"] = "Erreur lors de l'upload de l'image.";
                    ViewBag.Categories = await _context.Categories
                        .OrderBy(c => c.Nom)
                        .ToListAsync();
                    var vmErr = new Categorie { Nom = Nom ?? string.Empty, Description = Description ?? string.Empty, IdCategorieParent = IdCategorieParent };
                    return View(vmErr);
                }
            }

            var categorie = new Categorie
            {
                Nom = Nom.Trim(),
                Description = Description?.Trim() ?? string.Empty,
                UrlImage = urlImage,
                IdCategorieParent = IdCategorieParent == 0 ? null : IdCategorieParent
            };

            try
            {
                _logger.LogInformation("Ajout de la catégorie en base...");
                _context.Categories.Add(categorie);

                var result = await _context.SaveChangesAsync();

                _logger.LogInformation($"Résultat SaveChanges: {result} ligne(s)");
                _logger.LogInformation($"ID généré: {categorie.IdCategorie}");

                TempData["SuccessMessage"] = $"Catégorie '{categorie.Nom}' ajoutée avec succès.";
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException dbEx)
            {
                _logger.LogError(dbEx, "Erreur DbUpdateException lors de la création");
                _logger.LogError($"InnerException: {dbEx.InnerException?.Message}");

                TempData["ErrorMessage"] = $"Erreur de base de données: {dbEx.InnerException?.Message ?? dbEx.Message}";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur générale lors de la création");
                TempData["ErrorMessage"] = $"Erreur: {ex.Message}";
            }

            ViewBag.Categories = await _context.Categories
                .OrderBy(c => c.Nom)
                .ToListAsync();
            return View(new Categorie { Nom = Nom ?? string.Empty, Description = Description ?? string.Empty, IdCategorieParent = IdCategorieParent });
        }

        // GET: Admin/Categories/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var categorie = await _context.Categories.FindAsync(id);
            if (categorie == null)
            {
                TempData["ErrorMessage"] = "Catégorie introuvable.";
                return RedirectToAction(nameof(Index));
            }

            ViewBag.Categories = await _context.Categories
                .Where(c => c.IdCategorieParent == null && c.IdCategorie != id)
                .OrderBy(c => c.Nom)
                .ToListAsync();

            return View(categorie);
        }

        // POST: Admin/Categories/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Categorie model, IFormFile imageFile)
        {
            if (id != model.IdCategorie)
            {
                return NotFound();
            }

            ModelState.Remove("CategorieParent");
            ModelState.Remove("SousCategories");
            ModelState.Remove("Produits");
            ModelState.Remove("UrlImage");

            if (!ModelState.IsValid)
            {
                ViewBag.Categories = await _context.Categories
                    .Where(c => c.IdCategorieParent == null && c.IdCategorie != id)
                    .OrderBy(c => c.Nom)
                    .ToListAsync();
                return View(model);
            }

            try
            {
                var categorieDb = await _context.Categories.FindAsync(id);
                if (categorieDb == null)
                {
                    TempData["ErrorMessage"] = "Catégorie introuvable.";
                    return RedirectToAction(nameof(Index));
                }

                categorieDb.Nom = model.Nom.Trim();
                categorieDb.Description = model.Description?.Trim() ?? string.Empty;
                categorieDb.IdCategorieParent = model.IdCategorieParent == 0 ? null : model.IdCategorieParent;

                // Gestion de la nouvelle image
                if (imageFile != null && imageFile.Length > 0)
                {
                    var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
                    var extension = Path.GetExtension(imageFile.FileName).ToLowerInvariant();

                    if (allowedExtensions.Contains(extension))
                    {
                        // Supprimer l'ancienne image
                        if (!string.IsNullOrEmpty(categorieDb.UrlImage))
                        {
                            var oldImagePath = Path.Combine(_env.WebRootPath, categorieDb.UrlImage.TrimStart('/'));
                            if (System.IO.File.Exists(oldImagePath))
                            {
                                System.IO.File.Delete(oldImagePath);
                            }
                        }

                        // Sauvegarder la nouvelle
                        var uploadsDir = Path.Combine(_env.WebRootPath, "images", "categories");
                        Directory.CreateDirectory(uploadsDir);

                        var fileName = $"{Guid.NewGuid()}{extension}";
                        var filePath = Path.Combine(uploadsDir, fileName);

                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            await imageFile.CopyToAsync(stream);
                        }

                        categorieDb.UrlImage = $"/images/categories/{fileName}";
                    }
                }

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Catégorie '{model.Nom}' modifiée avec succès.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la modification");
                TempData["ErrorMessage"] = $"Erreur: {ex.Message}";

                ViewBag.Categories = await _context.Categories
                    .Where(c => c.IdCategorieParent == null && c.IdCategorie != id)
                    .OrderBy(c => c.Nom)
                    .ToListAsync();
                return View(model);
            }
        }

        // POST: Admin/Categories/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var categorie = await _context.Categories
                    .Include(c => c.SousCategories)
                    .Include(c => c.Produits)
                    .FirstOrDefaultAsync(c => c.IdCategorie == id);

                if (categorie == null)
                {
                    TempData["ErrorMessage"] = "Catégorie introuvable.";
                    return RedirectToAction(nameof(Index));
                }

                if (categorie.SousCategories != null && categorie.SousCategories.Any())
                {
                    TempData["ErrorMessage"] = "Impossible de supprimer: cette catégorie contient des sous-catégories.";
                    return RedirectToAction(nameof(Index));
                }

                if (categorie.Produits != null && categorie.Produits.Any())
                {
                    TempData["ErrorMessage"] = "Impossible de supprimer: cette catégorie contient des produits.";
                    return RedirectToAction(nameof(Index));
                }

                // Supprimer l'image
                if (!string.IsNullOrEmpty(categorie.UrlImage))
                {
                    var imagePath = Path.Combine(_env.WebRootPath, categorie.UrlImage.TrimStart('/'));
                    if (System.IO.File.Exists(imagePath))
                    {
                        System.IO.File.Delete(imagePath);
                    }
                }

                _context.Categories.Remove(categorie);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Catégorie '{categorie.Nom}' supprimée avec succès.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la suppression");
                TempData["ErrorMessage"] = $"Erreur: {ex.Message}";
                return RedirectToAction(nameof(Index));
            }
        }

        // GET: Admin/Categories/Details/5
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var categorie = await _context.Categories
                .Include(c => c.CategorieParent)
                .Include(c => c.SousCategories)
                .Include(c => c.Produits)
                .FirstOrDefaultAsync(c => c.IdCategorie == id);

            if (categorie == null)
            {
                TempData["ErrorMessage"] = "Catégorie introuvable.";
                return RedirectToAction(nameof(Index));
            }

            return View(categorie);
        }
    }
}