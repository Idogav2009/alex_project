using LegoClassLibrary.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LegoClassLibrary.ViewModels.Customer
{
    public class CartViewModel
    {
        public List<CartItem> CartItems { get; set; }
        public List<Products> Products { get; set; }

        // הסכום הכולל של העגלה
        public decimal TotalAmount { get; set; }
    }
}
