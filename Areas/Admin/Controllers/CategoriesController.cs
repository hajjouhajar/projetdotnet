using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ECommerceApp.Data;
using ECommerceApp.Models;

namespace ECommerceApp.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class CategoriesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _hostEnvironment;

        public CategoriesController(ApplicationDbContext context, IWebHostEnvironment hostEnvironment)
        {
            _context = context;
            _hostEnvironment = hostEnvironment;
        }

        // GET: Admin/Categories
        public async Task<IActionResult> Index()
        {
            var categories = await _context.Categories
                .Include(c => c.CategorieParent)
                .ToListAsync();
            return View(categories);
        }

        // GET: Admin/Categories/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var categorie = await _context.Categories
                .Include(c => c.CategorieParent)
                .FirstOrDefaultAsync(m => m.IdCategorie == id);

            if (categorie == null) return NotFound();

            return View(categorie);
        }

        // GET: Admin/Categories/Create
        public async Task<IActionResult> Create()
        {
            await PopulateParentCategoriesDropDownList();
            return View(new Categorie());
        }

        // POST: Admin/Categories/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Categorie model, IFormFile imageFile)
        {
            // Remove navigation properties from validation
            ModelState.Remove("CategorieParent");
            ModelState.Remove("SousCategories");
            ModelState.Remove("Produits");
            ModelState.Remove("UrlImage");

            // Normalize IdCategorieParent
            if (model.IdCategorieParent == 0)
            {
                model.IdCategorieParent = null; 
            }

            if (ModelState.IsValid)
            {
                // Image handling
                if (imageFile != null && imageFile.Length > 0)
                {
                    string uploadsDir = Path.Combine(_hostEnvironment.WebRootPath, "images", "categories");
                    if (!Directory.Exists(uploadsDir)) Directory.CreateDirectory(uploadsDir);

                    string fileName = Guid.NewGuid().ToString() + Path.GetExtension(imageFile.FileName);
                    string filePath = Path.Combine(uploadsDir, fileName);

                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await imageFile.CopyToAsync(fileStream);
                    }
                    model.UrlImage = "/images/categories/" + fileName;
                }
                else
                {
                     // Ensure UrlImage is not null if your logic requires it, based on SQL Schema it is NVARCHAR(MAX)
                     // If you want default empty string:
                     if (model.UrlImage == null) model.UrlImage = "";
                }

                _context.Add(model);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "La catégorie a été créée avec succès.";
                return RedirectToAction(nameof(Index));
            }

            // If we got here, something failed, redisplay form
            await PopulateParentCategoriesDropDownList(model.IdCategorieParent);
            return View(model);
        }

        // GET: Admin/Categories/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var categorie = await _context.Categories.FindAsync(id);
            if (categorie == null) return NotFound();

            await PopulateParentCategoriesDropDownList(categorie.IdCategorieParent, excludeId: categorie.IdCategorie);
            return View(categorie);
        }

        // POST: Admin/Categories/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Categorie model, IFormFile imageFile)
        {
            if (id != model.IdCategorie) return NotFound();

            ModelState.Remove("CategorieParent");
            ModelState.Remove("SousCategories");
            ModelState.Remove("Produits");
            ModelState.Remove("UrlImage"); // Don't validate UrlImage as we handle it manually or keep existing

            if (model.IdCategorieParent == 0)
            {
                model.IdCategorieParent = null;
            }

            // Prevent self-reference
            if (model.IdCategorieParent == id)
            {
                 ModelState.AddModelError("IdCategorieParent", "Une catégorie ne peut pas être son propre parent.");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    // Retrieve existing to keep image if not updated
                    var existingCategory = await _context.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.IdCategorie == id);
                    
                    if (imageFile != null && imageFile.Length > 0)
                    {
                         string uploadsDir = Path.Combine(_hostEnvironment.WebRootPath, "images", "categories");
                         if (!Directory.Exists(uploadsDir)) Directory.CreateDirectory(uploadsDir);
                         
                         string fileName = Guid.NewGuid().ToString() + Path.GetExtension(imageFile.FileName);
                         string filePath = Path.Combine(uploadsDir, fileName);

                         using (var fileStream = new FileStream(filePath, FileMode.Create))
                         {
                             await imageFile.CopyToAsync(fileStream);
                         }
                         model.UrlImage = "/images/categories/" + fileName;
                    }
                    else
                    {
                        // Keep old image
                        model.UrlImage = existingCategory?.UrlImage ?? "";
                    }

                    _context.Update(model);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!CategorieExists(model.IdCategorie)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }

            await PopulateParentCategoriesDropDownList(model.IdCategorieParent, excludeId: model.IdCategorie);
            return View(model);
        }

        // GET: Admin/Categories/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var categorie = await _context.Categories
                .Include(c => c.CategorieParent)
                .FirstOrDefaultAsync(m => m.IdCategorie == id);

            if (categorie == null) return NotFound();

            return View(categorie);
        }

        // POST: Admin/Categories/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var categorie = await _context.Categories
                .Include(c => c.SousCategories)
                .Include(c => c.Produits)
                .FirstOrDefaultAsync(c => c.IdCategorie == id);

            if (categorie != null)
            {
                if (categorie.SousCategories.Any() || categorie.Produits.Any())
                {
                    TempData["ErrorMessage"] = "Impossible de supprimer cette catégorie car elle contient des produits ou des sous-catégories.";
                    return RedirectToAction(nameof(Index));
                }

                _context.Categories.Remove(categorie);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "La catégorie a été supprimée.";
            }

            return RedirectToAction(nameof(Index));
        }

        private bool CategorieExists(int id)
        {
            return _context.Categories.Any(e => e.IdCategorie == id);
        }

        // Helper to populate the dropdown
        private async Task PopulateParentCategoriesDropDownList(object selectedCategory = null, int? excludeId = null)
        {
            var categoriesQuery = _context.Categories.AsQueryable();

            if (excludeId.HasValue)
            {
                 // Exclude self and any children to prevent cycles (simplified: just exclude self for now)
                 categoriesQuery = categoriesQuery.Where(c => c.IdCategorie != excludeId.Value);
            }

            var categories = await categoriesQuery.OrderBy(c => c.Nom).ToListAsync();
            
            // KEY FIX: Use "ParentCategoriesList" to avoid naming conflict with "IdCategorieParent"
            ViewData["ParentCategoriesList"] = new SelectList(categories, "IdCategorie", "Nom", selectedCategory);
        }
    }
}