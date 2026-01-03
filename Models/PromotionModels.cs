using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ECommerceApp.Models
{
    public class Promotion
    {
        [Key]
        public int IdPromotion { get; set; }

        [Required]
        [StringLength(100)]
        public string Nom { get; set; } = string.Empty;

        [StringLength(50)]
        public string CodePromo { get; set; } // Nullable by default for strings if not required, but good to be explicit if needed. SQL says NULL.

        [StringLength(500)]
        public string Description { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        public string TypeReduction { get; set; } = "Pourcentage"; // 'Pourcentage' or 'MontantFixe'

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal ValeurReduction { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal MontantMinCommande { get; set; } = 0;

        [Required]
        public DateTime DateDebut { get; set; }

        [Required]
        public DateTime DateFin { get; set; }

        public bool EstActif { get; set; } = true;

        public virtual ICollection<PromotionProduit> PromotionProduits { get; set; } = new List<PromotionProduit>();
        public virtual ICollection<PromotionCategorie> PromotionCategories { get; set; } = new List<PromotionCategorie>();
    }

    public class PromotionProduit
    {
        [Key, Column(Order = 0)]
        public int IdPromotion { get; set; }

        [Key, Column(Order = 1)]
        public int IdProduit { get; set; }

        [ForeignKey("IdPromotion")]
        public virtual Promotion Promotion { get; set; }

        [ForeignKey("IdProduit")]
        public virtual Produit Produit { get; set; }
    }

    public class PromotionCategorie
    {
        [Key, Column(Order = 0)]
        public int IdPromotion { get; set; }

        [Key, Column(Order = 1)]
        public int IdCategorie { get; set; }

        [ForeignKey("IdPromotion")]
        public virtual Promotion Promotion { get; set; }

        [ForeignKey("IdCategorie")]
        public virtual Categorie Categorie { get; set; }
    }
}
