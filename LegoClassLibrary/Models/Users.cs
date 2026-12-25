using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using LegoClassLibrary.Attributes;
namespace LegoClassLibrary.Models
{
    public class Users
    {
        [Key]
        public int UserId { get; set; }

        [Required(ErrorMessage = "Username is required")]
        [StringLength(20, MinimumLength = 3, ErrorMessage = "Username must be between 3 and 20 characters")]
        public string UserName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email address format")]
        public string Email { get; set; } = string.Empty;

        // Never sent to the client or read from it
        [JsonIgnore]
        public string PasswordHash { get; set; } = string.Empty;

        [Required(ErrorMessage = "Full name is required")]
        [CapitalLetter(ErrorMessage = "Full name must start with a capital letter")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Phone number is required")]
        [IsraeliPhone(ErrorMessage = "Phone number must be a valid Israeli mobile number (e.g., 0501234567)")]
        public string Phone { get; set; } = string.Empty;

        [StringLength(200, ErrorMessage = "Address cannot exceed 200 characters")]
        public string Address { get; set; } = string.Empty;

        public bool IsAdmin { get; set; }
    }
}