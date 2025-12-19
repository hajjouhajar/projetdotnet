using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using ECommerceApp.Models;

namespace ECommerceApp.ViewModels
{
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Le nom est requis")]
        public string Nom { get; set; } = string.Empty;

        [Required(ErrorMessage = "Le prénom est requis")]
        public string Prenom { get; set; } = string.Empty;

        [Required(ErrorMessage = "L'email est requis")]
        [EmailAddress(ErrorMessage = "Email invalide")]
        public string Email { get; set; } = string.Empty;

        [Phone(ErrorMessage = "Téléphone invalide")]
        public string Telephone { get; set; } = string.Empty;

        [Required(ErrorMessage = "Le mot de passe est requis")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Le mot de passe doit contenir au moins 6 caractères")]
        [DataType(DataType.Password)]
        public string MotDePasse { get; set; } = string.Empty;

        [Required(ErrorMessage = "Veuillez confirmer le mot de passe")]
        [Compare("MotDePasse", ErrorMessage = "Les mots de passe ne correspondent pas")]
        [DataType(DataType.Password)]
        public string ConfirmMotDePasse { get; set; } = string.Empty;
    }

    public class LoginViewModel
    {
        [Required(ErrorMessage = "L'email est requis")]
        [EmailAddress(ErrorMessage = "Email invalide")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Le mot de passe est requis")]
        [DataType(DataType.Password)]
        public string MotDePasse { get; set; } = string.Empty;
    }

    public class EditProfileViewModel
    {
        [Required(ErrorMessage = "Le nom est requis")]
        public string Nom { get; set; } = string.Empty;

        [Required(ErrorMessage = "Le prénom est requis")]
        public string Prenom { get; set; } = string.Empty;

        [Required(ErrorMessage = "L'email est requis")]
        [EmailAddress(ErrorMessage = "Email invalide")]
        public string Email { get; set; } = string.Empty;

        [Phone(ErrorMessage = "Téléphone invalide")]
        public string Telephone { get; set; } = string.Empty;
    }

    public class HomeViewModel
    {
        public List<Categorie> Categories { get; set; } = new List<Categorie>();
        public List<Produit> ProduitsMisEnAvant { get; set; } = new List<Produit>();
    }

    public class DashboardViewModel
    {
        public decimal TotalVentes { get; set; }
        public decimal VentesMoisCourant { get; set; }
        public int NombreCommandes { get; set; }
        public int CommandesEnAttente { get; set; }
        public int NombreProduits { get; set; }
        public int NombreClients { get; set; }
        public List<Commande> CommandesRecentes { get; set; } = new List<Commande>();
        public List<ProduitPopulaireViewModel> ProduitsPopulaires { get; set; } = new List<ProduitPopulaireViewModel>();
        public int ProduitsStockFaible { get; set; }
    }

    public class ProduitPopulaireViewModel
    {
        public Produit Produit { get; set; }
        public int QuantiteVendue { get; set; }
    }

    public class AdminProduitViewModel
    {
        public int IdProduit { get; set; }

        [Required]
        public string Nom { get; set; } = string.Empty;

        [Required]
        public string Description { get; set; } = string.Empty;

        public string Marque { get; set; } = string.Empty;

        [Required]
        [Range(0.01, double.MaxValue)]
        public decimal PrixBase { get; set; }

        [Required]
        public int IdCategorie { get; set; }

        public bool EstMisEnAvant { get; set; }

        [Required]
        [Range(0, int.MaxValue)]
        public int QuantiteStock { get; set; }
    }

    public class ErrorViewModel
    {
        public string RequestId { get; set; } = string.Empty;
        public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
    }
}