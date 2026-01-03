using Microsoft.EntityFrameworkCore;
using ECommerceApp.Models;
using System;

namespace ECommerceApp.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Utilisateur> Utilisateurs { get; set; }
        public DbSet<Adresse> Adresses { get; set; }
        public DbSet<Categorie> Categories { get; set; }
        public DbSet<Produit> Produits { get; set; }
        public DbSet<VarianteProduit> VariantesProduit { get; set; }
        public DbSet<ImageProduit> ImagesProduit { get; set; }
        public DbSet<AvisClient> AvisClients { get; set; }
        public DbSet<ModeLivraison> ModesLivraison { get; set; }
        public DbSet<Commande> Commandes { get; set; }
        public DbSet<LigneCommande> LignesCommande { get; set; }
        public DbSet<Panier> Paniers { get; set; }
        public DbSet<ArticlePanier> ArticlesPanier { get; set; }
        public DbSet<Promotion> Promotions { get; set; }
        public DbSet<PromotionProduit> PromotionProduits { get; set; }
        public DbSet<PromotionCategorie> PromotionCategories { get; set; }




        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configuration des index pour les performances
            modelBuilder.Entity<Produit>()
                .HasIndex(p => p.Nom);

            modelBuilder.Entity<Produit>()
                .HasIndex(p => new { p.IdCategorie, p.Marque });

            modelBuilder.Entity<VarianteProduit>()
                .HasIndex(v => v.IdProduit);

            modelBuilder.Entity<Commande>()
                .HasIndex(c => c.IdUtilisateur);

            // Configuration des clés composites pour les Promotions
            modelBuilder.Entity<PromotionProduit>()
                .HasKey(pp => new { pp.IdPromotion, pp.IdProduit });

            modelBuilder.Entity<PromotionCategorie>()
                .HasKey(pc => new { pc.IdPromotion, pc.IdCategorie });

            // Seed des données initiales
            modelBuilder.Entity<ModeLivraison>().HasData(
                new ModeLivraison { IdModeLivraison = 1, Nom = "Standard", Frais = 30m, DelaiEstime = "3-5 jours ouvrables" },
                new ModeLivraison { IdModeLivraison = 2, Nom = "Express", Frais = 60m, DelaiEstime = "1-2 jours ouvrables" },
                new ModeLivraison { IdModeLivraison = 3, Nom = "Point Relais", Frais = 20m, DelaiEstime = "4-6 jours ouvrables" }
            );

            modelBuilder.Entity<Categorie>().HasData(
                new Categorie { IdCategorie = 1, Nom = "Huiles Essentielles", Description = "Huiles essentielles naturelles et bio" },
                new Categorie { IdCategorie = 2, Nom = "Cosmétiques Naturels", Description = "Produits de beauté naturels" },
                new Categorie { IdCategorie = 3, Nom = "Produits Bio", Description = "Produits biologiques certifiés" },
                new Categorie { IdCategorie = 4, Nom = "Aromathérapie", Description = "Produits pour l'aromathérapie" }
            );

            modelBuilder.Entity<Utilisateur>().HasData(
                new Utilisateur
                {
                    IdUtilisateur = 1,
                    Nom = "Admin",
                    Prenom = "Système",
                    Email = "admin@ecommerce.ma",
                    Telephone = "0600000000",
                    MotDePasseHache = "hash_placeholder",
                    SelMotDePasse = "salt_placeholder",
                    Role = "Admin",
                    EstActif = true,
                    DateCreation = new DateTime(2025, 1, 1)
                }
            );
        }
    }
}