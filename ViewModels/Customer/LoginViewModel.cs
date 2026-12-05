using System.ComponentModel.DataAnnotations;

namespace LegoClassLibrary.ViewModels.Customer
{
    /// <summary>
    /// מסך התחברות (4): אימייל וסיסמה.
    /// </summary>
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email address format")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required")]
        public string Password { get; set; } = string.Empty;
    }
}
