using LegoClassLibrary.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LegoClassLibrary.ViewModels.Admin
{
    public class AdminDashboardViewModel
    {
        public List<Products> Products { get; set; }
        public List<Categories> Categories { get; set; }
        public List<Orders> Orders { get; set; }
        public List<OrderItems> OrderItems { get; set; }

        // Summary numbers
        public int ProductsCount { get; set; }
        public int OpenOrdersCount { get; set; }
        public int LowStockCount { get; set; }
        public decimal TotalRevenue { get; set; }
    }
}
