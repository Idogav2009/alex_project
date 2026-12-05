using System.ComponentModel.DataAnnotations;
using LegoClassLibrary.Attributes;

namespace LegoClassLibrary.ViewModels.Customer
{
    /// <summary>
    /// מסך הרשמה (3): הנתונים שהמשתמש ממלא בטופס.
    /// הסיסמה מגיעה כטקסט גלוי, ולפני השמירה היא מגובבת ב-PBKDF2 ונשמרת ב-Users.PasswordHash.
    /// </summary>
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Username is required")]
        [StringLength(20, MinimumLength = 3, ErrorMessage = "Username must be between 3 and 20 characters")]
        public string UserName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email address format")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required")]
        [StringLength(30, MinimumLength = 6, ErrorMessage = "Password must be between 6 and 30 characters")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please confirm the password")]
        [Compare("Password", ErrorMessage = "Passwords do not match")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Full name is required")]
        [CapitalLetter(ErrorMessage = "Full name must start with a capital letter")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Phone number is required")]
        [IsraeliPhone(ErrorMessage = "Phone number must be a valid Israeli mobile number (e.g., 0501234567)")]
        public string Phone { get; set; } = string.Empty;

        [StringLength(200, ErrorMessage = "Address cannot exceed 200 characters")]
        public string Address { get; set; } = string.Empty;
    }
}
