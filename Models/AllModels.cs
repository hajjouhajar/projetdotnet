using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ECommerceApp.Models
{
    public class Utilisateur
    {
        [Key]
        public int IdUtilisateur { get; set; }

        [Required]
        [StringLength(50)]
        public string Nom { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string Prenom { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string Email { get; set; } = string.Empty;

        [StringLength(20)]
        public string Telephone { get; set; } = string.Empty;

        [Required]
        public string MotDePasseHache { get; set; } = string.Empty;

        [Required]
        public string SelMotDePasse { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        public string Role { get; set; } = "Client";

        public bool EstActif { get; set; } = true;

        public DateTime DateCreation { get; set; } = DateTime.Now;

        // Password reset token (nullable)
        public string PasswordResetToken { get; set; }
        public DateTime? PasswordResetTokenExpiry { get; set; }

        public virtual ICollection<Adresse> Adresses { get; set; } = new List<Adresse>();
        public virtual ICollection<Commande> Commandes { get; set; } = new List<Commande>();
        public virtual ICollection<AvisClient> Avis { get; set; } = new List<AvisClient>();
    }

    public class Adresse
    {
        [Key]
        public int IdAdresse { get; set; }

        [Required]
        public int IdUtilisateur { get; set; }

        [Required]
        [StringLength(200)]
        public string Rue { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string Ville { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        public string CodePostal { get; set; } = string.Empty;

        [StringLength(50)]
        public string Pays { get; set; } = "Maroc";

        public bool EstDefaut { get; set; }

        [ForeignKey("IdUtilisateur")]
        public virtual Utilisateur Utilisateur { get; set; }
    }

    public class Categorie
    {
        [Key]
        public int IdCategorie { get; set; }

        [Required]
        [StringLength(100)]
        public string Nom { get; set; } = string.Empty;

        [StringLength(500)]
        public string Description { get; set; } = string.Empty;

        public string UrlImage { get; set; } = string.Empty;

        public int? IdCategorieParent { get; set; }

        [ForeignKey("IdCategorieParent")]
        public virtual Categorie CategorieParent { get; set; }

        public virtual ICollection<Categorie> SousCategories { get; set; } = new List<Categorie>();
        public virtual ICollection<Produit> Produits { get; set; } = new List<Produit>();
        public virtual ICollection<PromotionCategorie> PromotionCategories { get; set; } = new List<PromotionCategorie>();
    }

    public class Produit
    {
        [Key]
        public int IdProduit { get; set; }

        [Required]
        public int IdCategorie { get; set; }

        [Required]
        [StringLength(200)]
        public string Nom { get; set; } = string.Empty;

        [Required]
        public string Description { get; set; } = string.Empty;

        [StringLength(100)]
        public string Marque { get; set; } = string.Empty;

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal PrixBase { get; set; }

        public bool EstMisEnAvant { get; set; }

        public bool EstSupprime { get; set; }

        public DateTime DateCreation { get; set; } = DateTime.Now;

        [ForeignKey("IdCategorie")]
        public virtual Categorie Categorie { get; set; }

        public virtual ICollection<VarianteProduit> Variantes { get; set; } = new List<VarianteProduit>();
        public virtual ICollection<ImageProduit> Images { get; set; } = new List<ImageProduit>();
        public virtual ICollection<AvisClient> Avis { get; set; } = new List<AvisClient>();
        public virtual ICollection<PromotionProduit> PromotionProduits { get; set; } = new List<PromotionProduit>();
    }

    public class VarianteProduit
    {
        [Key]
        public int IdVariante { get; set; }

        [Required]
        public int IdProduit { get; set; }

        [StringLength(50)]
        public string Couleur { get; set; } = string.Empty;

        [StringLength(50)]
        public string Taille { get; set; } = string.Empty;

        [StringLength(100)]
        public string CodeSKU { get; set; } = string.Empty;

        [Column(TypeName = "decimal(18,2)")]
        public decimal AjustementPrix { get; set; }

        [Required]
        public int QuantiteStock { get; set; }

        [ForeignKey("IdProduit")]
        public virtual Produit Produit { get; set; }

        public virtual ICollection<LigneCommande> LignesCommande { get; set; } = new List<LigneCommande>();
        public virtual ICollection<ArticlePanier> ArticlesPanier { get; set; } = new List<ArticlePanier>();
    }

    public class ImageProduit
    {
        [Key]
        public int IdImage { get; set; }

        [Required]
        public int IdProduit { get; set; }

        [Required]
        public string UrlImage { get; set; } = string.Empty;

        public bool EstPrincipale { get; set; }

        [ForeignKey("IdProduit")]
        public virtual Produit Produit { get; set; }
    }

    public class AvisClient
    {
        [Key]
        public int IdAvis { get; set; }

        [Required]
        public int IdProduit { get; set; }

        [Required]
        public int IdUtilisateur { get; set; }

        [Required]
        public int Note { get; set; }

        [StringLength(1000)]
        public string Commentaire { get; set; } = string.Empty;

        public DateTime DateCreation { get; set; } = DateTime.Now;

        [ForeignKey("IdProduit")]
        public virtual Produit Produit { get; set; }

        [ForeignKey("IdUtilisateur")]
        public virtual Utilisateur Utilisateur { get; set; }
    }

    public class ModeLivraison
    {
        [Key]
        public int IdModeLivraison { get; set; }

        [Required]
        [StringLength(100)]
        public string Nom { get; set; } = string.Empty;

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Frais { get; set; }

        [StringLength(100)]
        public string DelaiEstime { get; set; } = string.Empty;

        public virtual ICollection<Commande> Commandes { get; set; } = new List<Commande>();
    }

    public class Commande
    {
        [Key]
        public int IdCommande { get; set; }

        [Required]
        public int IdUtilisateur { get; set; }

        public DateTime DateCommande { get; set; } = DateTime.Now;

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal MontantTotal { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal FraisLivraison { get; set; }

        [Required]
        [StringLength(50)]
        public string Statut { get; set; } = "EnAttente";

        [Required]
        public string AdresseLivraisonSnapshot { get; set; } = string.Empty;

        [Required]
        public int IdModeLivraison { get; set; }

        [StringLength(100)]
        public string NumeroSuivi { get; set; } = string.Empty;

        [ForeignKey("IdUtilisateur")]
        public virtual Utilisateur Utilisateur { get; set; }

        [ForeignKey("IdModeLivraison")]
        public virtual ModeLivraison ModeLivraison { get; set; }

        public virtual ICollection<LigneCommande> Lignes { get; set; } = new List<LigneCommande>();
    }

    public class LigneCommande
    {
        [Key]
        public int IdLigneCommande { get; set; }

        [Required]
        public int IdCommande { get; set; }

        [Required]
        public int IdVariante { get; set; }

        [Required]
        public int Quantite { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal PrixUnitaire { get; set; }

        [ForeignKey("IdCommande")]
        public virtual Commande Commande { get; set; }

        [ForeignKey("IdVariante")]
        public virtual VarianteProduit Variante { get; set; }
    }

    public class Panier
    {
        [Key]
        public int IdPanier { get; set; }

        public int? IdUtilisateur { get; set; }

        public DateTime DateCreation { get; set; } = DateTime.Now;

        [ForeignKey("IdUtilisateur")]
        public virtual Utilisateur Utilisateur { get; set; }

        public virtual ICollection<ArticlePanier> Articles { get; set; } = new List<ArticlePanier>();
    }

    public class ArticlePanier
    {
        [Key]
        public int IdArticlePanier { get; set; }

        [Required]
        public int IdPanier { get; set; }

        [Required]
        public int IdVariante { get; set; }

        [Required]
        public int Quantite { get; set; }

        [ForeignKey("IdPanier")]
        public virtual Panier Panier { get; set; }

        [ForeignKey("IdVariante")]
        public virtual VarianteProduit Variante { get; set; }
    }

}