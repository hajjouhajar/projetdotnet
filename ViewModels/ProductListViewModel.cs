using System.Collections.Generic;
using ECommerceApp.Models;

namespace ECommerceApp.ViewModels
{
    public class ProductListViewModel
    {
        public IEnumerable<Produit> Produits { get; set; } = new List<Produit>();
        public IEnumerable<Categorie> Categories { get; set; } = new List<Categorie>();
        public IEnumerable<string> Marques { get; set; } = new List<string>();
        
        // Current Filter State
        public string? CurrentSearchString { get; set; }
        public int? CurrentCategoryId { get; set; }
        public decimal? CurrentMinPrice { get; set; }
        public decimal? CurrentMaxPrice { get; set; }
        public string? CurrentBrand { get; set; }
        public bool CurrentInStock { get; set; }
    }
}
