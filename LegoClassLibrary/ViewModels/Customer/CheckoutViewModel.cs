using System.ComponentModel.DataAnnotations;
using LegoClassLibrary.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LegoClassLibrary.ViewModels.Customer
{
    public class CheckoutViewModel
    {
        public Users User { get; set; }
        public List<CartItem> CartItems { get; set; }
        public List<Products> Products { get; set; }
        public Orders Order { get; set; }
        public List<OrderItems> OrderItems { get; set; }

        // פרטי תשלום לסימולציה בלבד - לא נשמרים במסד הנתונים
        [Required(ErrorMessage = "Card number is required")]
        [RegularExpression(@"^\d{16}$", ErrorMessage = "Card number must contain 16 digits")]
        public string CardNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Expiry date is required")]
        [RegularExpression(@"^(0[1-9]|1[0-2])/\d{2}$", ErrorMessage = "Expiry date must be in MM/YY format")]
        public string CardExpiry { get; set; } = string.Empty;

        [Required(ErrorMessage = "CVV is required")]
        [RegularExpression(@"^\d{3}$", ErrorMessage = "CVV must contain 3 digits")]
        public string CardCvv { get; set; } = string.Empty;
    }
}
