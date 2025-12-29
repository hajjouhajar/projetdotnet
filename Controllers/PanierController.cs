using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ECommerceApp.Data;
using ECommerceApp.Models;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace ECommerceApp.Controllers
{
    public class PanierController : Controller
    {
        private readonly ApplicationDbContext _context;

        public PanierController(ApplicationDbContext context)
        {
            _context = context;
        }

        private async Task<Panier> GetPanierAsync()
        {
            Panier panier = null;

            // 1. Check if user is logged in
            if (User.Identity.IsAuthenticated)
            {
                var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (int.TryParse(userIdString, out int userId))
                {
                    panier = await _context.Paniers
                        .Include(p => p.Articles).ThenInclude(a => a.Variante).ThenInclude(v => v.Produit).ThenInclude(pr => pr.Images)
                        .FirstOrDefaultAsync(p => p.IdUtilisateur == userId);

                    if (panier == null)
                    {
                        // Check if we have a cookie cart to link
                        if (Request.Cookies.TryGetValue("NatureMarketCartId", out string cartIdStr) && int.TryParse(cartIdStr, out int cartId))
                        {
                            panier = await _context.Paniers
                                .Include(p => p.Articles)
                                .FirstOrDefaultAsync(p => p.IdPanier == cartId && p.IdUtilisateur == null);
                            
                            if (panier != null)
                            {
                                panier.IdUtilisateur = userId;
                                _context.Update(panier);
                                await _context.SaveChangesAsync();
                            }
                        }
                    }

                    if (panier == null)
                    {
                        panier = new Panier { IdUtilisateur = userId, DateCreation = DateTime.Now };
                        _context.Paniers.Add(panier);
                        await _context.SaveChangesAsync();
                    }
                }
            }
            else
            {
                // 2. Anonymous user - check cookie
                if (Request.Cookies.TryGetValue("NatureMarketCartId", out string cartIdStr) && int.TryParse(cartIdStr, out int cartId))
                {
                    panier = await _context.Paniers
                        .Include(p => p.Articles).ThenInclude(a => a.Variante).ThenInclude(v => v.Produit).ThenInclude(pr => pr.Images)
                        .FirstOrDefaultAsync(p => p.IdPanier == cartId);
                }

                if (panier == null)
                {
                    panier = new Panier { DateCreation = DateTime.Now };
                    _context.Paniers.Add(panier);
                    await _context.SaveChangesAsync();
                    
                    // Set cookie
                    Response.Cookies.Append("NatureMarketCartId", panier.IdPanier.ToString(), new CookieOptions
                    {
                        Expires = DateTime.Now.AddDays(30),
                        HttpOnly = true,
                        IsEssential = true
                    });
                }
            }

            return panier;
        }

        public async Task<IActionResult> Index()
        {
            var panier = await GetPanierAsync();
            if (panier != null)
            {
                 panier.Articles = panier.Articles.Where(a => a.Variante.Produit != null && !a.Variante.Produit.EstSupprime).ToList();
            }
            return View(panier);
        }

        [HttpPost]
        public async Task<IActionResult> Ajouter(int idProduit, int idVariante, int quantite = 1)
        {
            var panier = await GetPanierAsync();

            var article = panier.Articles.FirstOrDefault(a => a.IdVariante == idVariante);

            if (article != null)
            {
                article.Quantite += quantite;
                _context.ArticlesPanier.Update(article);
            }
            else
            {
                // Verify variant exists and has stock
                var variante = await _context.VariantesProduit
                    .Include(v => v.Produit)
                    .FirstOrDefaultAsync(v => v.IdVariante == idVariante);

                if (variante == null || variante.Produit.EstSupprime) return NotFound("Variante non trouvée ou produit supprimé");
                if (variante.QuantiteStock < quantite) return BadRequest("Stock insuffisant");

                article = new ArticlePanier
                {
                    IdPanier = panier.IdPanier,
                    IdVariante = idVariante,
                    Quantite = quantite
                };
                _context.ArticlesPanier.Add(article);
            }

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Produit ajouté au panier avec succès !";
            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> UpdateQuantity(int articleId, int quantite)
        {
            var article = await _context.ArticlesPanier.FindAsync(articleId);
            if (article == null) return NotFound();

            if (quantite <= 0)
            {
                _context.ArticlesPanier.Remove(article);
            }
            else
            {
                // Check stock if needed (optional for now)
                article.Quantite = quantite;
                _context.ArticlesPanier.Update(article);
            }

            await _context.SaveChangesAsync();
            return Ok();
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
            return RedirectToAction("Index");
        }
    }
}