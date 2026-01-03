using System;
using System.Linq;
using System.Collections.Generic;
using ECommerceApp.Models;

namespace ECommerceApp.Services
{
    public interface IPromotionService
    {
        Promotion? GetBestPromotion(Produit produit);
        decimal CalculateDiscountedPrice(Produit produit);
        decimal CalculateDiscountedPrice(Produit produit, Promotion? promotion);
    }

    public class PromotionService : IPromotionService
    {
        public Promotion? GetBestPromotion(Produit produit)
        {
            if (produit == null) return null;

            var now = DateTime.Now;

            // 1. Check Product-specific promotions
            var productPromotions = produit.PromotionProduits?
                .Select(pp => pp.Promotion)
                .Where(p => p.EstActif && p.DateDebut <= now && p.DateFin >= now)
                .ToList() ?? new List<Promotion>();

            // 2. Check Category-specific promotions
            var categoryPromotions = produit.Categorie?.PromotionCategories?
                .Select(pc => pc.Promotion)
                .Where(p => p.EstActif && p.DateDebut <= now && p.DateFin >= now)
                .ToList() ?? new List<Promotion>();

            // Combine and finding the best one
            // Priority: Product > Category? Or just Lowest Price?
            // Usually lowest price (highest discount) is best for customer.
            
            var allPromotions = productPromotions.Concat(categoryPromotions);

            Promotion? bestPromotion = null;
            decimal bestPrice = produit.PrixBase;

            foreach (var promo in allPromotions)
            {
                decimal price = CalculatePriceWithPromotion(produit.PrixBase, promo);
                if (price < bestPrice)
                {
                    bestPrice = price;
                    bestPromotion = promo;
                }
            }

            return bestPromotion;
        }

        public decimal CalculateDiscountedPrice(Produit produit)
        {
            var bestPromo = GetBestPromotion(produit);
            return CalculateDiscountedPrice(produit, bestPromo);
        }

        public decimal CalculateDiscountedPrice(Produit produit, Promotion? promotion)
        {
            if (promotion == null) return produit.PrixBase;
            return CalculatePriceWithPromotion(produit.PrixBase, promotion);
        }

        private decimal CalculatePriceWithPromotion(decimal originalPrice, Promotion promotion)
        {
            if (promotion.TypeReduction == "Pourcentage")
            {
                return originalPrice * (1 - (promotion.ValeurReduction / 100m));
            }
            else // MontantFixe
            {
                return Math.Max(0, originalPrice - promotion.ValeurReduction);
            }
        }
    }
}
