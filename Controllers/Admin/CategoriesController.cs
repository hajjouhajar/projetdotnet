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

namespace ECommerceApp.Controllers.Admin
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    [Route("Admin/Categories")]
    public class CategoriesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<CategoriesController> _logger;

        public CategoriesController(ApplicationDbContext context, IWebHostEnvironment env, ILogger<CategoriesController> logger)
        {
            _context = context;
            _env = env;
            _logger = logger;
        }

        // GET: Admin/Categories
        [HttpGet("")]
        public async Task<IActionResult> Index()
        {
            var categories = await _context.Categories
                .Include(c => c.CategorieParent)
                .OrderBy(c => c.Nom)
                .ToListAsync();
            return View(categories);
        }

        // GET: Admin/Categories/Create
        [HttpGet("Create")]
        public async Task<IActionResult> Create()
        {
            ViewBag.Categories = await _context.Categories.ToListAsync();
            return View(new Categorie());
        }

        // POST: Admin/Categories/Create
        [HttpPost("Create")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Categorie model, IFormFile imageFile)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Categories = await _context.Categories.ToListAsync();
                return View(model);
            }

            string urlImage = model.UrlImage ?? string.Empty;

            if (imageFile != null && imageFile.Length > 0)
            {
                var uploadsDir = Path.Combine(_env.WebRootPath, "images", "categories");
                if (!Directory.Exists(uploadsDir)) Directory.CreateDirectory(uploadsDir);

                var fileName = Path.GetFileNameWithoutExtension(Path.GetRandomFileName()) + Path.GetExtension(imageFile.FileName);
                var filePath = Path.Combine(uploadsDir, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await imageFile.CopyToAsync(stream);
                }

                urlImage = "/images/categories/" + fileName;
            }

            var categorie = new Categorie
            {
                Nom = model.Nom,
                Description = model.Description,
                UrlImage = urlImage,
                IdCategorieParent = model.IdCategorieParent
            };

            try
            {
                _context.Categories.Add(categorie);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Catégorie ajoutée avec succès.";
                return RedirectToAction(nameof(Index));
            }
            catch (System.Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la création de la catégorie");
                TempData["ErrorMessage"] = "Erreur lors de l'ajout de la catégorie : " + ex.Message;
                ViewBag.Categories = await _context.Categories.ToListAsync();
                return View(model);
            }
        }
    }
}
