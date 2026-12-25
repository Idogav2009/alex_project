using System.ComponentModel.DataAnnotations;
using LegoClassLibrary.Models;

namespace LegoClassLibrary.ViewModels.Customer
{
    /// <summary>
    /// Screen 5: user details and number of orders.
    /// </summary>
    public class ProfileViewModel
    {
        public Users User { get; set; }
        public int OrdersCount { get; set; }

        // New password (null = no change)
        [StringLength(30, MinimumLength = 6, ErrorMessage = "Password must be between 6 and 30 characters")]
        public string? NewPassword { get; set; }

        [Compare("NewPassword", ErrorMessage = "Passwords do not match")]
        public string? ConfirmNewPassword { get; set; }
    }
}
