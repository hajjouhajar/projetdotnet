using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using ECommerceApp.Data;
using ECommerceApp.ViewModels;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace ECommerceApp.Controllers.Admin
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    [Route("Admin/Dashboard")]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var today = DateTime.Today;
            var thisMonth = new DateTime(today.Year, today.Month, 1);
            var lastMonth = thisMonth.AddMonths(-1);

            // Statistiques principales
            var model = new DashboardViewModel
            {
                // Ventes totales
                TotalVentes = await _context.Commandes
                    .Where(c => c.Statut != "Annulee")
                    .SumAsync(c => (decimal?)c.MontantTotal) ?? 0,

                // Ventes du mois en cours
                VentesMoisCourant = await _context.Commandes
                    .Where(c => c.DateCommande >= thisMonth && c.Statut != "Annulee")
                    .SumAsync(c => (decimal?)c.MontantTotal) ?? 0,

                // Ventes du mois précédent
                VentesMoisPrecedent = await _context.Commandes
                    .Where(c => c.DateCommande >= lastMonth && c.DateCommande < thisMonth && c.Statut != "Annulee")
                    .SumAsync(c => (decimal?)c.MontantTotal) ?? 0,

                // Commandes en attente
                CommandesEnAttente = await _context.Commandes
                    .Where(c => c.Statut == "EnAttente")
                    .CountAsync(),

                // Nombre de clients
                NombreClients = await _context.Utilisateurs
                    .Where(u => u.Role == "Client")
                    .CountAsync(),

                // Nouveaux clients ce mois
                NouveauxClientsMoisCourant = await _context.Utilisateurs
                    .Where(u => u.Role == "Client" && u.DateCreation >= thisMonth)
                    .CountAsync(),

                // Commandes récentes
                CommandesRecentes = await _context.Commandes
                    .Include(c => c.Utilisateur)
                    .OrderByDescending(c => c.DateCommande)
                    .Take(10)
                    .ToListAsync(),

                // Produits populaires
                ProduitsPopulaires = await _context.LignesCommande
                    .Include(l => l.Variante)
                        .ThenInclude(v => v.Produit)
                    .GroupBy(l => l.Variante.Produit)
                    .Select(g => new ProduitPopulaireViewModel
                    {
                        Produit = g.Key,
                        QuantiteVendue = g.Sum(l => l.Quantite),
                        RevenuTotal = g.Sum(l => l.Quantite * l.PrixUnitaire)
                    })
                    .OrderByDescending(p => p.QuantiteVendue)
                    .Take(5)
                    .ToListAsync(),

                // Produits avec stock faible
                ProduitsStockFaibleList = await _context.VariantesProduit
                    .Include(v => v.Produit)
                    .Where(v => v.QuantiteStock < 10 && !v.Produit.EstSupprime)
                    .OrderBy(v => v.QuantiteStock)
                    .Take(10)
                    .ToListAsync(),

                // Statistiques par statut
                StatistiquesParStatut = await _context.Commandes
                    .GroupBy(c => c.Statut)
                    .Select(g => new StatutCommandeViewModel
                    {
                        Statut = g.Key,
                        Nombre = g.Count(),
                        MontantTotal = g.Sum(c => c.MontantTotal)
                    })
                    .ToListAsync(),

                // Ventes par jour (7 derniers jours)
                VentesParJour = await GetVentesParJour(7)
            };

            // Calcul du taux de croissance
            if (model.VentesMoisPrecedent > 0)
            {
                model.TauxCroissance = ((model.VentesMoisCourant - model.VentesMoisPrecedent) / model.VentesMoisPrecedent) * 100;
            }

            // Panier moyen
            var commandesValidees = await _context.Commandes
                .Where(c => c.Statut != "Annulee")
                .ToListAsync();

            if (commandesValidees.Any())
            {
                model.PanierMoyen = commandesValidees.Average(c => c.MontantTotal);
            }

            return View(model);
        }

        private async Task<List<VenteParJourViewModel>> GetVentesParJour(int nombreJours)
        {
            var startDate = DateTime.Today.AddDays(-nombreJours);
            var ventes = await _context.Commandes
                .Where(c => c.DateCommande >= startDate && c.Statut != "Annulee")
                .GroupBy(c => c.DateCommande.Date)
                .Select(g => new VenteParJourViewModel
                {
                    Date = g.Key,
                    NombreCommandes = g.Count(),
                    MontantTotal = g.Sum(c => c.MontantTotal)
                })
                .OrderBy(v => v.Date)
                .ToListAsync();

            // Remplir les jours manquants avec 0
            var result = new List<VenteParJourViewModel>();
            for (int i = 0; i < nombreJours; i++)
            {
                var date = DateTime.Today.AddDays(-nombreJours + i + 1);
                var vente = ventes.FirstOrDefault(v => v.Date == date);
                result.Add(vente ?? new VenteParJourViewModel
                {
                    Date = date,
                    NombreCommandes = 0,
                    MontantTotal = 0
                });
            }

            return result;
        }
    }
}