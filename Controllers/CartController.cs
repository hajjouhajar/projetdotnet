using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ECommerceApp.Data;
using ECommerceApp.Models;
using System.Linq;
using System.Threading.Tasks;

namespace ECommerceApp.Controllers
{
    [Authorize]
    public class CartController : Controller
    {
        private readonly ApplicationDbContext _context;
        public CartController(ApplicationDbContext context) => _context = context;

        public async Task<IActionResult> Index()
        {
            var userId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier).Value);
            var panier = await _context.Paniers
                .Include(p => p.Articles).ThenInclude(a => a.Variante).ThenInclude(v => v.Produit)
                .FirstOrDefaultAsync(p => p.IdUtilisateur == userId);

            return View(panier ?? new Panier());
        }

        [HttpPost]
        public async Task<IActionResult> Add(int idVariante, int quantite = 1)
        {
            var userId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier).Value);
            var panier = await _context.Paniers.Include(p => p.Articles).FirstOrDefaultAsync(p => p.IdUtilisateur == userId);
            if (panier == null)
            {
                panier = new Panier { IdUtilisateur = userId };
                _context.Paniers.Add(panier);
                await _context.SaveChangesAsync();
            }

            var article = await _context.ArticlesPanier.FirstOrDefaultAsync(a => a.IdPanier == panier.IdPanier && a.IdVariante == idVariante);
            if (article == null)
            {
                article = new ArticlePanier { IdPanier = panier.IdPanier, IdVariante = idVariante, Quantite = quantite };
                _context.ArticlesPanier.Add(article);
            }
            else
            {
                article.Quantite += quantite;
            }

            await _context.SaveChangesAsync();
            return RedirectToAction("Index", "Produits");
        }

        [HttpPost]
        public async Task<IActionResult> Update(int idArticle, int quantite)
        {
            var article = await _context.ArticlesPanier.FindAsync(idArticle);
            if (article == null) return NotFound();

            if (quantite <= 0) _context.ArticlesPanier.Remove(article);
            else article.Quantite = quantite;

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Remove(int idArticle)
        {
            var article = await _context.ArticlesPanier.FindAsync(idArticle);
            if (article == null) return NotFound();
            _context.ArticlesPanier.Remove(article);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
    }
}