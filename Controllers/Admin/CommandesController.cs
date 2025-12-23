using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using ECommerceApp.Data;
using ECommerceApp.Models;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace ECommerceApp.Controllers.Admin
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    [Route("Admin/Commandes")]
    public class CommandesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CommandesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Toutes les commandes avec filtres
        [HttpGet("")]
        public async Task<IActionResult> Index(string statut = "", string search = "", int page = 1, int pageSize = 20)
        {
            var query = _context.Commandes
                .Include(c => c.Utilisateur)
                .Include(c => c.ModeLivraison)
                .Include(c => c.Lignes)
                .AsQueryable();

            if (!string.IsNullOrEmpty(statut) && statut != "Tous")
            {
                query = query.Where(c => c.Statut == statut);
            }

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(c =>
                    c.IdCommande.ToString().Contains(search) ||
                    c.Utilisateur.Nom.Contains(search) ||
                    c.Utilisateur.Email.Contains(search) ||
                    c.NumeroSuivi.Contains(search));
            }

            var totalItems = await query.CountAsync();
            var commandes = await query
                .OrderByDescending(c => c.DateCommande)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.Statut = statut;
            ViewBag.Search = search;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            ViewBag.TotalItems = totalItems;

            // Liste des statuts disponibles
            ViewBag.Statuts = new List<string> { "EnAttente", "Validee", "EnPreparation", "Expediee", "Livree", "Annulee" };

            return View(commandes);
        }

        // GET: Détails d'une commande
        [HttpGet("Details/{id}")]
        public async Task<IActionResult> Details(int id)
        {
            var commande = await _context.Commandes
                .Include(c => c.Utilisateur)
                .Include(c => c.ModeLivraison)
                .Include(c => c.Lignes)
                    .ThenInclude(l => l.Variante)
                        .ThenInclude(v => v.Produit)
                            .ThenInclude(p => p.Images)
                .FirstOrDefaultAsync(c => c.IdCommande == id);

            if (commande == null) return NotFound();

            // Liste des statuts disponibles pour le changement
            ViewBag.Statuts = new List<string> { "EnAttente", "Validee", "EnPreparation", "Expediee", "Livree", "Annulee" };

            return View(commande);
        }

        // POST: Changer le statut d'une commande
        [HttpPost("ChangerStatut")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangerStatut(int id, string nouveauStatut)
        {
            var commande = await _context.Commandes.FindAsync(id);
            if (commande == null) return NotFound();

            var statutsValides = new[] { "EnAttente", "Validee", "EnPreparation", "Expediee", "Livree", "Annulee" };
            if (!statutsValides.Contains(nouveauStatut))
            {
                TempData["ErrorMessage"] = "Statut invalide.";
                return RedirectToAction(nameof(Details), new { id });
            }

            // Prevent direct transition from EnAttente -> Livree: enforce EnPreparation first
            if (nouveauStatut == "Livree" && commande.Statut == "EnAttente")
            {
                commande.Statut = "EnPreparation";
                await _context.SaveChangesAsync();
                TempData["ErrorMessage"] = "Impossible de passer directement de 'EnAttente' à 'Livree'. Le statut a été changé en 'EnPreparation'.";
                return RedirectToAction(nameof(Details), new { id });
            }

            commande.Statut = nouveauStatut;

            // Si annulée, remettre les produits en stock
            if (nouveauStatut == "Annulee")
            {
                var lignes = await _context.LignesCommande
                    .Include(l => l.Variante)
                    .Where(l => l.IdCommande == id)
                    .ToListAsync();

                foreach (var ligne in lignes)
                {
                    ligne.Variante.QuantiteStock += ligne.Quantite;
                }
            }

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Statut changé vers '{commande.Statut}' avec succès.";

            return RedirectToAction(nameof(Details), new { id });
        }

        // POST: Mettre à jour le numéro de suivi
        [HttpPost("MettreAJourSuivi")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MettreAJourSuivi(int id, string numeroSuivi)
        {
            var commande = await _context.Commandes.FindAsync(id);
            if (commande == null) return NotFound();

            commande.NumeroSuivi = numeroSuivi;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Numéro de suivi mis à jour.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // GET: Générer la facture PDF
        [HttpGet("Facture/{id}")]
        public async Task<IActionResult> Facture(int id)
        {
            var commande = await _context.Commandes
                .Include(c => c.Utilisateur)
                .Include(c => c.ModeLivraison)
                .Include(c => c.Lignes)
                    .ThenInclude(l => l.Variante)
                        .ThenInclude(v => v.Produit)
                .FirstOrDefaultAsync(c => c.IdCommande == id);

            if (commande == null) return NotFound();

            // Générer le HTML de la facture
            var htmlContent = GenerateFactureHTML(commande);

            // Convertir en PDF (simulation)
            var pdfBytes = System.Text.Encoding.UTF8.GetBytes(htmlContent);

            return File(pdfBytes, "application/pdf", $"Facture_{commande.IdCommande}.pdf");
        }

        // GET: Générer bordereau de livraison
        [HttpGet("Bordereau/{id}")]
        public async Task<IActionResult> Bordereau(int id)
        {
            var commande = await _context.Commandes
                .Include(c => c.Utilisateur)
                .Include(c => c.ModeLivraison)
                .Include(c => c.Lignes)
                    .ThenInclude(l => l.Variante)
                        .ThenInclude(v => v.Produit)
                .FirstOrDefaultAsync(c => c.IdCommande == id);

            if (commande == null) return NotFound();

            // Générer le HTML du bordereau
            var htmlContent = GenerateBordereauHTML(commande);

            var pdfBytes = System.Text.Encoding.UTF8.GetBytes(htmlContent);
            return File(pdfBytes, "application/pdf", $"Bordereau_{commande.IdCommande}.pdf");
        }

        private string GenerateFactureHTML(Commande commande)
        {
            return $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'>
    <title>Facture #{commande.IdCommande}</title>
    <style>
        body {{ font-family: Arial, sans-serif; margin: 40px; color: #333; }}
        .header {{ text-align: center; border-bottom: 2px solid #D4A650; padding-bottom: 20px; margin-bottom: 30px; }}
        .company-info {{ text-align: center; margin-bottom: 30px; }}
        .section {{ margin-bottom: 25px; }}
        table {{ width: 100%; border-collapse: collapse; margin-top: 20px; }}
        th {{ background-color: #f5f1e8; color: #5C4A33; font-weight: 600; }}
        th, td {{ border: 1px solid #ddd; padding: 12px; text-align: left; }}
        .total-row {{ background-color: #f9f9f9; font-weight: bold; }}
        .footer {{ margin-top: 50px; text-align: center; font-size: 12px; color: #666; }}
        .badge {{ padding: 5px 10px; border-radius: 4px; }}
    </style>
</head>
<body>
    <div class='company-info'>
        <h1>NatureBoutique</h1>
        <p>Produits bio et naturels</p>
        <p>Contact: contact@natureboutique.com | Tel: +212 5 XX XX XX XX</p>
    </div>

    <div class='header'>
        <h2>FACTURE</h2>
        <p><strong>N° {commande.IdCommande}</strong></p>
        <p>Date: {commande.DateCommande:dd/MM/yyyy HH:mm}</p>
        <p>Statut: <span class='badge' style='background-color:#D4A650;color:white;'>{commande.Statut}</span></p>
    </div>

    <div class='section'>
        <h3>📋 Informations Client</h3>
        <p><strong>Nom:</strong> {commande.Utilisateur.Prenom} {commande.Utilisateur.Nom}</p>
        <p><strong>Email:</strong> {commande.Utilisateur.Email}</p>
        <p><strong>Téléphone:</strong> {commande.Utilisateur.Telephone}</p>
    </div>

    <div class='section'>
        <h3>📍 Adresse de Livraison</h3>
        <p>{commande.AdresseLivraisonSnapshot}</p>
        <p><strong>Mode de livraison:</strong> {commande.ModeLivraison?.Nom}</p>
        <p><strong>Numéro de suivi:</strong> {commande.NumeroSuivi}</p>
    </div>

    <div class='section'>
        <h3>🛍️ Détails de la Commande</h3>
        <table>
            <thead>
                <tr>
                    <th>Produit</th>
                    <th>Quantité</th>
                    <th>Prix unitaire</th>
                    <th>Total</th>
                </tr>
            </thead>
            <tbody>
                {string.Join("", commande.Lignes.Select(l => $@"
                <tr>
                    <td>{l.Variante.Produit.Nom}</td>
                    <td style='text-align: center;'>{l.Quantite}</td>
                    <td>{l.PrixUnitaire:C}</td>
                    <td><strong>{(l.PrixUnitaire * l.Quantite):C}</strong></td>
                </tr>"))}
                <tr>
                    <td colspan='3' style='text-align: right;'><strong>Frais de livraison:</strong></td>
                    <td><strong>{commande.FraisLivraison:C}</strong></td>
                </tr>
                <tr class='total-row'>
                    <td colspan='3' style='text-align: right;'><strong>TOTAL TTC:</strong></td>
                    <td><strong style='font-size: 18px;'>{commande.MontantTotal:C}</strong></td>
                </tr>
            </tbody>
        </table>
    </div>

    <div class='footer'>
        <p>NatureBoutique - Merci pour votre confiance !</p>
        <p>Cette facture a été générée automatiquement le {DateTime.Now:dd/MM/yyyy à HH:mm}</p>
    </div>
</body>
</html>";
        }

        private string GenerateBordereauHTML(Commande commande)
        {
            return $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'>
    <title>Bordereau de Livraison #{commande.IdCommande}</title>
    <style>
        body {{ font-family: Arial, sans-serif; margin: 40px; }}
        .header {{ text-align: center; border-bottom: 2px solid #000; padding-bottom: 20px; margin-bottom: 30px; }}
        .section {{ margin-bottom: 25px; }}
        table {{ width: 100%; border-collapse: collapse; margin-top: 15px; }}
        th, td {{ border: 1px solid #ddd; padding: 10px; text-align: left; }}
        th {{ background-color: #f0f0f0; }}
        .signature {{ margin-top: 50px; border-top: 1px solid #000; padding-top: 10px; }}
    </style>
</head>
<body>
    <div class='header'>
        <h1>BORDEREAU DE LIVRAISON</h1>
        <p><strong>Commande N° {commande.IdCommande}</strong></p>
        <p>Date: {commande.DateCommande:dd/MM/yyyy HH:mm}</p>
        <p>Numéro de suivi: {commande.NumeroSuivi}</p>
    </div>

    <div class='section'>
        <h3>📦 Informations Client</h3>
        <p><strong>Nom:</strong> {commande.Utilisateur.Prenom} {commande.Utilisateur.Nom}</p>
        <p><strong>Téléphone:</strong> {commande.Utilisateur.Telephone}</p>
    </div>

    <div class='section'>
        <h3>📍 Adresse de Livraison</h3>
        <p>{commande.AdresseLivraisonSnapshot}</p>
    </div>

    <div class='section'>
        <h3>📋 Contenu du Colis</h3>
        <table>
            <thead>
                <tr>
                    <th>Produit</th>
                    <th>Quantité</th>
                    <th>À vérifier</th>
                </tr>
            </thead>
            <tbody>
                {string.Join("", commande.Lignes.Select(l => $@"
                <tr>
                    <td>{l.Variante.Produit.Nom}</td>
                    <td style='text-align: center;'>{l.Quantite}</td>
                    <td style='text-align: center;'>□</td>
                </tr>"))}
            </tbody>
        </table>
    </div>

    <div class='signature'>
        <p>Signature du livreur: _____________________________</p>
        <p>Signature du client: _____________________________</p>
        <p>Date de réception: _____________________________</p>
    </div>
</body>
</html>";
        }
    }
}