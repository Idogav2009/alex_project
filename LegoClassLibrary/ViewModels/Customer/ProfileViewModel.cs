using System.ComponentModel.DataAnnotations;
using LegoClassLibrary.Models;

namespace LegoClassLibrary.ViewModels.Customer
{
    /// <summary>
    /// מסך פרופיל אישי (5): פרטי המשתמש וכתובת המשלוח, ומספר ההזמנות שלו.
    /// </summary>
    public class ProfileViewModel
    {
        public Users User { get; set; }
        public int OrdersCount { get; set; }

        // שינוי סיסמה (לא חובה: null = הסיסמה לא משתנה)
        [StringLength(30, MinimumLength = 6, ErrorMessage = "Password must be between 6 and 30 characters")]
        public string? NewPassword { get; set; }

        [Compare("NewPassword", ErrorMessage = "Passwords do not match")]
        public string? ConfirmNewPassword { get; set; }
    }
}
