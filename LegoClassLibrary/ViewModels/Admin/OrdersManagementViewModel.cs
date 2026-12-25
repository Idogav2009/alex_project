using LegoClassLibrary.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LegoClassLibrary.ViewModels.Admin
{
    public class OrdersManagementViewModel
    {
        public List<Orders> Orders { get; set; }
        public List<OrderItems> OrderItems { get; set; }
        public List<Products> Products { get; set; }
        public List<Users> Users { get; set; }

        // לרשימת הסטטוסים (ComboBox)
        public List<OrderStatus> OrderStatuses { get; set; } = new List<OrderStatus>();
    }
}
