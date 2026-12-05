using System.ComponentModel.DataAnnotations;

namespace LegoClassLibrary.ViewModels.Admin
{
    /// <summary>
    /// מסך התחברות מנהל (10): אימייל וסיסמה. ההרשאה נבדקת מול Users.IsAdmin.
    /// </summary>
    public class AdminLoginViewModel
    {
        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email address format")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required")]
        public string Password { get; set; } = string.Empty;
    }
}
