using System.ComponentModel.DataAnnotations;

namespace LegoClassLibrary.ViewModels.Admin
{
    // Screen 10: admin login.
    public class AdminLoginViewModel
    {
        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email address format")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required")]
        public string Password { get; set; } = string.Empty;
    }
}
