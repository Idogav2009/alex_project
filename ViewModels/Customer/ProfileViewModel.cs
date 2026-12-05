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
    }
}
