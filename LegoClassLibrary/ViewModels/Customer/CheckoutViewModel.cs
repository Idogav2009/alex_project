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
    }
}
