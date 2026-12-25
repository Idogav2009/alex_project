using System.ComponentModel.DataAnnotations;
using LegoClassLibrary.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LegoClassLibrary.ViewModels.Customer
{
    public class ProductDetailsViewModel
    {
        public Products Product { get; set; }
        public Categories Category { get; set; }

        // More products from the same category
        public List<Products> RelatedProducts { get; set; } = new List<Products>();

        // Quantity to add to the cart
        [Range(1, 100, ErrorMessage = "Quantity must be between 1 and 100")]
        public int Quantity { get; set; } = 1;
    }
}
