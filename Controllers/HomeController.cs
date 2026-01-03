using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ECommerceApp.Data;
using ECommerceApp.ViewModels;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace ECommerceApp.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var model = new HomeViewModel
            {
                Categories = await _context.Categories
                    .Where(c => c.IdCategorieParent == null)
                    .Take(4)
                    .ToListAsync(),
                ProduitsMisEnAvant = await _context.Produits
                    .Include(p => p.Images)
                    .Include(p => p.Avis)
                    .Include(p => p.PromotionProduits).ThenInclude(pp => pp.Promotion)
                    .Include(p => p.Categorie).ThenInclude(c => c.PromotionCategories).ThenInclude(pc => pc.Promotion)
                    .Where(p => p.EstMisEnAvant && !p.EstSupprime)
                    .Take(8)
                    .ToListAsync()
            };

            ViewBag.CartCount = await GetCartCount();
            return View(model);
        }

        private async Task<int> GetCartCount()
        {
            if (User.Identity.IsAuthenticated)
            {
                var userId = GetUserId();
                if (userId > 0)
                {
                    var panier = await _context.Paniers
                        .Include(p => p.Articles)
                        .FirstOrDefaultAsync(p => p.IdUtilisateur == userId);
                    return panier?.Articles.Sum(a => a.Quantite) ?? 0;
                }
            }
            return 0;
        }

        public async Task<IActionResult> Contact()
        {
            ViewBag.CartCount = await GetCartCount();
            return View();
        }

        // Action utilisée pour la route NotFound - Masque intentionnellement la méthode héritée
        public new IActionResult NotFound()
        {
            Response.StatusCode = 404;
            return View("NotFound");
        }

        private int GetUserId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim != null && int.TryParse(userIdClaim.Value, out int userId))
            {
                return userId;
            }
            return 0;
        }
    }
}
