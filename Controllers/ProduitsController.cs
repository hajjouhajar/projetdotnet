using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ECommerceApp.Data;
using ECommerceApp.Models;
using ECommerceApp.ViewModels;
using System.Linq;
using System.Threading.Tasks;
using System;

namespace ECommerceApp.Controllers
{
    public class ProduitsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ProduitsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(int? categorieId, string search, int page = 1, int pageSize = 12)
        {
            var query = _context.Produits
                .Include(p => p.Categorie)
                .Include(p => p.Images)
                .Include(p => p.Variantes)
                .Include(p => p.Avis)
                .Where(p => !p.EstSupprime);

            if (categorieId.HasValue)
            {
                query = query.Where(p => p.IdCategorie == categorieId.Value);
            }

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(p => p.Nom.Contains(search) || 
                                         p.Description.Contains(search) || 
                                         p.Marque.Contains(search));
            }

            var totalItems = await query.CountAsync();
            var produits = await query
                .OrderByDescending(p => p.EstMisEnAvant)
                .ThenByDescending(p => p.DateCreation)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var categories = await _context.Categories.ToListAsync();

            ViewBag.Categories = categories;
            ViewBag.CategorieId = categorieId;
            ViewBag.Search = search;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            ViewBag.CartCount = await GetCartCount();

            return View(produits);
        }

        public async Task<IActionResult> Details(int id)
        {
            var produit = await _context.Produits
                .Include(p => p.Categorie)
                .Include(p => p.Images)
                .Include(p => p.Variantes)
                .Include(p => p.Avis)
                    .ThenInclude(a => a.Utilisateur)
                .FirstOrDefaultAsync(p => p.IdProduit == id && !p.EstSupprime);

            if (produit == null)
            {
                return NotFound();
            }

            var produitsSimilaires = await _context.Produits
                .Include(p => p.Images)
                .Where(p => p.IdCategorie == produit.IdCategorie && 
                           p.IdProduit != id && 
                           !p.EstSupprime)
                .Take(4)
                .ToListAsync();

            ViewBag.ProduitsSimilaires = produitsSimilaires;
            ViewBag.CartCount = await GetCartCount();

            return View(produit);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddAvis(int idProduit, int note, string commentaire)
        {
            if (!User.Identity.IsAuthenticated)
            {
                // redirect to login with returnUrl
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Details", "Produits", new { id = idProduit }) });
            }

            var userId = GetUserId();
            if (userId == 0)
            {
                TempData["ErrorMessage"] = "Impossible d'identifier l'utilisateur.";
                return RedirectToAction("Details", new { id = idProduit });
            }

            if (note < 1 || note > 5)
            {
                TempData["ErrorMessage"] = "Veuillez sélectionner une note valide (1-5).";
                return RedirectToAction("Details", new { id = idProduit });
            }

            if (string.IsNullOrWhiteSpace(commentaire) || commentaire.Length < 5)
            {
                TempData["ErrorMessage"] = "Le commentaire doit contenir au moins 5 caractères.";
                return RedirectToAction("Details", new { id = idProduit });
            }

            var produit = await _context.Produits.FindAsync(idProduit);
            if (produit == null)
            {
                return NotFound();
            }

            var avis = new AvisClient
            {
                IdProduit = idProduit,
                IdUtilisateur = userId,
                Note = note,
                Commentaire = commentaire,
                DateCreation = DateTime.Now
            };

            _context.AvisClients.Add(avis);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Merci pour votre avis !";
            return RedirectToAction("Details", new { id = idProduit });
        }

        public async Task<IActionResult> Search(string q)
        {
            if (string.IsNullOrEmpty(q))
            {
                return RedirectToAction("Index");
            }

            return RedirectToAction("Index", new { search = q });
        }

        public async Task<IActionResult> Categorie(int id)
        {
            return RedirectToAction("Index", new { categorieId = id });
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

