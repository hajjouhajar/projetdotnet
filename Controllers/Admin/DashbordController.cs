using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using ECommerceApp.Data;
using ECommerceApp.ViewModels;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace ECommerceApp.Controllers.Admin
{
    [Area("Admin")] // ✅ OBLIGATOIRE pour le routing
    [Authorize(Roles = "Admin")]
    public class DashbordController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DashbordController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var today = DateTime.Today;
            var thisMonth = new DateTime(today.Year, today.Month, 1);

            var model = new DashboardViewModel
            {
                TotalVentes = await _context.Commandes
                    .Where(c => c.Statut != "Annulee")
                    .SumAsync(c => (decimal?)c.MontantTotal) ?? 0,

                VentesMoisCourant = await _context.Commandes
                    .Where(c => c.DateCommande >= thisMonth && c.Statut != "Annulee")
                    .SumAsync(c => (decimal?)c.MontantTotal) ?? 0,

                NombreCommandes = await _context.Commandes.CountAsync(),

                CommandesEnAttente = await _context.Commandes
                    .Where(c => c.Statut == "EnAttente")
                    .CountAsync(),

                NombreProduits = await _context.Produits
                    .Where(p => !p.EstSupprime)
                    .CountAsync(),

                NombreClients = await _context.Utilisateurs
                    .Where(u => u.Role == "Client")
                    .CountAsync(),

                CommandesRecentes = await _context.Commandes
                    .Include(c => c.Utilisateur)
                    .Include(c => c.Lignes)
                    .OrderByDescending(c => c.DateCommande)
                    .Take(10)
                    .ToListAsync(),

                ProduitsPopulaires = await _context.LignesCommande
                    .GroupBy(l => l.Variante.Produit)
                    .Select(g => new ProduitPopulaireViewModel
                    {
                        Produit = g.Key,
                        QuantiteVendue = g.Sum(l => l.Quantite)
                    })
                    .OrderByDescending(p => p.QuantiteVendue)
                    .Take(5)
                    .ToListAsync(),

                ProduitsStockFaible = await _context.VariantesProduit
                    .Where(v => v.QuantiteStock < 10)
                    .CountAsync()
            };

            return View(model);
        }
    }
}