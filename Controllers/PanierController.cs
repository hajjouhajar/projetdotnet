using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ECommerceApp.Data;
using ECommerceApp.Models;
using System.Linq;
using System.Threading.Tasks;

namespace ECommerceApp.Controllers
{
    public class PanierController : Controller
    {
        private readonly ApplicationDbContext _context;

        public PanierController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            if (!User.Identity.IsAuthenticated)
            {
                return RedirectToAction("Login", "Account");
            }

            var userId = GetUserId();
            var panier = await _context.Paniers
                .Include(p => p.Articles)
                    .ThenInclude(a => a.Variante)
                        .ThenInclude(v => v.Produit)
                            .ThenInclude(pr => pr.Images)
                .FirstOrDefaultAsync(p => p.IdUtilisateur == userId);

            if (panier == null)
            {
                panier = new Panier { IdUtilisateur = userId };
                _context.Paniers.Add(panier);
                await _context.SaveChangesAsync();
            }

            ViewBag.CartCount = panier.Articles.Sum(a => a.Quantite);
            return View(panier);
        }

        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> Add(int? productId, int varianteId = 0, int quantite = 1)
        {
            if (!User.Identity.IsAuthenticated)
            {
                return Json(new { success = false, message = "Veuillez vous connecter" });
            }

            var userId = GetUserId();
            var panier = await _context.Paniers
                .Include(p => p.Articles)
                .FirstOrDefaultAsync(p => p.IdUtilisateur == userId);

            if (panier == null)
            {
                panier = new Panier { IdUtilisateur = userId };
                _context.Paniers.Add(panier);
                await _context.SaveChangesAsync();
            }

            if (varianteId == 0 && productId.HasValue)
            {
                var variante = await _context.VariantesProduit
                    .FirstOrDefaultAsync(v => v.IdProduit == productId.Value && v.QuantiteStock > 0);

                if (variante == null)
                {
                    return Json(new { success = false, message = "Produit non disponible" });
                }

                varianteId = variante.IdVariante;
            }
            else if (!productId.HasValue && varianteId == 0)
            {
                return Json(new { success = false, message = "Produit non spécifié" });
            }

            var articleExistant = panier.Articles.FirstOrDefault(a => a.IdVariante == varianteId);

            if (articleExistant != null)
            {
                articleExistant.Quantite += quantite;
            }
            else
            {
                panier.Articles.Add(new ArticlePanier
                {
                    IdPanier = panier.IdPanier,
                    IdVariante = varianteId,
                    Quantite = quantite
                });
            }

            await _context.SaveChangesAsync();
            return Json(new { success = true, message = "Produit ajouté au panier" });
        }

        [HttpPost]
        public async Task<IActionResult> Remove(int articleId)
        {
            var article = await _context.ArticlesPanier.FindAsync(articleId);
            if (article != null)
            {
                _context.ArticlesPanier.Remove(article);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> UpdateQuantity(int articleId, int quantite)
        {
            var article = await _context.ArticlesPanier.FindAsync(articleId);
            if (article != null && quantite > 0)
            {
                article.Quantite = quantite;
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        private int GetUserId()
        {
            var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
            if (userIdClaim != null)
            {
                return int.Parse(userIdClaim.Value);
            }
            return 0;
        }
    }
}