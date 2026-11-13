using System.ComponentModel.DataAnnotations;
using LegoClassLibrary.Attributes;

namespace LegoClassLibrary.Models
{
    public class Products
    {
        [Key]
        public int productId { get; set; }

        [Required(ErrorMessage = "Category ID is required")]
        public int categoryId { get; set; }

        [Required(ErrorMessage = "Product name cannot be empty")]
        [StringLength(100, ErrorMessage = "Product name cannot exceed 100 characters")]
        [CapitalLetter(ErrorMessage = "Product name must start with a capital letter")]
        public string ProductName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Price is required")]
        [PositivePrice(ErrorMessage = "Price must be a positive number greater than zero")]
        public decimal Price { get; set; }

        [Required(ErrorMessage = "Stock quantity is required")]
        [Range(0, 10000, ErrorMessage = "Stock quantity must be non-negative")]
        public int StoceQuantity { get; set; }

        public string ImageUrl { get; set; } = string.Empty;
    }
}