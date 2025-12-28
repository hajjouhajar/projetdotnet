using ECommerceApp.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace ECommerceApp.ViewModels
{
    // ========== AUTHENTIFICATION ==========
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Le nom est requis")]
        [StringLength(50)]
        public string Nom { get; set; }

        [Required(ErrorMessage = "Le prénom est requis")]
        [StringLength(50)]
        public string Prenom { get; set; }

        [Required(ErrorMessage = "L'email est requis")]
        [EmailAddress(ErrorMessage = "Email invalide")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Le téléphone est requis")]
        [Phone(ErrorMessage = "Numéro de téléphone invalide")]
        public string Telephone { get; set; }

        [Required(ErrorMessage = "Le mot de passe est requis")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Le mot de passe doit contenir au moins 6 caractères")]
        [DataType(DataType.Password)]
        public string MotDePasse { get; set; }

        [Required(ErrorMessage = "La confirmation est requise")]
        [Compare("MotDePasse", ErrorMessage = "Les mots de passe ne correspondent pas")]
        [DataType(DataType.Password)]
        public string ConfirmationMotDePasse { get; set; }
    }

    public class LoginViewModel
    {
        [Required(ErrorMessage = "L'email est requis")]
        [EmailAddress]
        public string Email { get; set; }

        [Required(ErrorMessage = "Le mot de passe est requis")]
        [DataType(DataType.Password)]
        public string MotDePasse { get; set; }

        public bool ResterConnecte { get; set; }
    }

    public class EditProfileViewModel
    {
        [Required]
        public string Nom { get; set; }

        [Required]
        public string Prenom { get; set; }

        [Required]
        [EmailAddress]
        public string Email { get; set; }

        [Phone]
        public string Telephone { get; set; }
    }

    public class ResetPasswordViewModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; }
    }

    public class ChangePasswordViewModel
    {
        [Required]
        [DataType(DataType.Password)]
        public string AncienMotDePasse { get; set; }

        [Required]
        [StringLength(100, MinimumLength = 6)]
        [DataType(DataType.Password)]
        public string NouveauMotDePasse { get; set; }

        [Required]
        [Compare("NouveauMotDePasse")]
        [DataType(DataType.Password)]
        public string ConfirmNouveauMotDePasse { get; set; }
    }

    // ========== CHECKOUT ==========
    public class CheckoutViewModel
    {
        public Utilisateur Utilisateur { get; set; }
        public Panier Panier { get; set; }
        public List<Adresse> Adresses { get; set; }
        public List<ModeLivraison> ModesLivraison { get; set; }

        // Pour ajouter une nouvelle adresse
        public AdresseViewModel NouvelleAdresse { get; set; }

        // Sélections
        public int AdresseSelectionneeId { get; set; }
        public int ModeLivraisonSelectionneId { get; set; }
    }

    public class AdresseViewModel
    {
        [Required(ErrorMessage = "La rue est requise")]
        [StringLength(200)]
        public string Rue { get; set; }

        [Required(ErrorMessage = "La ville est requise")]
        [StringLength(100)]
        public string Ville { get; set; }

        [Required(ErrorMessage = "Le code postal est requis")]
        [StringLength(20)]
        public string CodePostal { get; set; }

        [StringLength(50)]
        public string Pays { get; set; } = "Maroc";

        public bool EstDefaut { get; set; }
    }

    // ========== ADMIN DASHBOARD ==========
    public class DashboardViewModel
    {
        public decimal TotalVentes { get; set; }
        public decimal VentesMoisCourant { get; set; }
        public decimal VentesMoisPrecedent { get; set; }
        public decimal TauxCroissance { get; set; }
        public int CommandesEnAttente { get; set; }
        public int NombreClients { get; set; }
        public int NouveauxClientsMoisCourant { get; set; }
        public decimal PanierMoyen { get; set; }

        // Added aliases/compatibility properties used by views
        public int NombreCommandes { get; set; }
        public int NombreProduits { get; set; }
        public int ProduitsStockFaible { get; set; }

        public List<Commande> CommandesRecentes { get; set; }
        public List<ProduitPopulaireViewModel> ProduitsPopulaires { get; set; }
        public List<VarianteProduit> ProduitsStockFaibleList { get; set; }
        public List<StatutCommandeViewModel> StatistiquesParStatut { get; set; }
        public List<VenteParJourViewModel> VentesParJour { get; set; }
    }

    public class ProduitPopulaireViewModel
    {
        public Produit Produit { get; set; }
        public int QuantiteVendue { get; set; }
        public decimal RevenuTotal { get; set; }
    }

    public class StatutCommandeViewModel
    {
        public string Statut { get; set; }
        public int Nombre { get; set; }
        public decimal MontantTotal { get; set; }
    }

    public class VenteParJourViewModel
    {
        public DateTime Date { get; set; }
        public int NombreCommandes { get; set; }
        public decimal MontantTotal { get; set; }
    }

    // ========== ADMIN PRODUITS ==========
    public class AdminProduitViewModel
    {
        public int IdProduit { get; set; }

        [Required(ErrorMessage = "Le nom est requis")]
        [StringLength(200)]
        public string Nom { get; set; }

        [Required(ErrorMessage = "La description est requise")]
        public string Description { get; set; }

        [Required(ErrorMessage = "Le prix est requis")]
        [Range(0.01, double.MaxValue, ErrorMessage = "Le prix doit être supérieur à 0")]
        public decimal PrixBase { get; set; }

        [Required(ErrorMessage = "La catégorie est requise")]
        public int IdCategorie { get; set; }

        public bool EstMisEnAvant { get; set; }

        // Keep QuantiteStock for simple/bulk scenarios or total count display in list
        [Range(0, int.MaxValue, ErrorMessage = "Le stock ne peut pas être négatif")]
        public int QuantiteStock { get; set; }

        public List<VarianteViewModel> Variantes { get; set; } = new List<VarianteViewModel>();
    }

    public class VarianteViewModel
    {
        public int IdVariante { get; set; }
        public string Couleur { get; set; }
        public string Taille { get; set; }
        public string CodeSKU { get; set; }
        public decimal AjustementPrix { get; set; }
        public int QuantiteStock { get; set; }
    }

    // ========== HOME ==========
    public class HomeViewModel
    {
        public List<Categorie> Categories { get; set; }
        public List<Produit> ProduitsMisEnAvant { get; set; }
    }

    // ========== FILTRES PRODUITS ==========
    public class FiltreProduitsViewModel
    {
        public int? CategorieId { get; set; }
        public string Search { get; set; }
        public decimal? PrixMin { get; set; }
        public decimal? PrixMax { get; set; }
        public string Marque { get; set; }
        public bool? DisponibleUniquement { get; set; }
        public string TriPar { get; set; } // prix-asc, prix-desc, nom, nouveaute, populaire
    }

    // Error view model used by Views/Shared/Error.cshtml
    public class ErrorViewModel
    {
        public string RequestId { get; set; }
        public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
    }
}