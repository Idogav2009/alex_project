using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

using LegoClassLibrary.Attributes;

namespace LegoClassLibrary.Models
{
    public class Categories
    {

        public int CategoryId { get; set; }

        [Required(ErrorMessage = "Category name cannot be empty")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "Category name must be between 2 and 50 characters")]
        [CapitalLetter(ErrorMessage = "Category name must start with a capital letter")]
        [NormalLetter(ErrorMessage = "Capital letter only in the first place")]
        public string CategoryName { get; set; } = string.Empty;
        [Required(ErrorMessage = "Category name cannot be empty")]
        [StringLength(250, ErrorMessage = "Description cannot exceed 250 characters")]
        public string Description { get; set; } = string.Empty;
    }
}