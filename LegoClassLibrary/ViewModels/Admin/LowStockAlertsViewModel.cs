using LegoClassLibrary.Models;

namespace LegoClassLibrary.ViewModels.Admin
{
    // Screen 16: products with low stock.
    public class LowStockAlertsViewModel
    {
        public int Threshold { get; set; } = 5;
        public List<Products> LowStockProducts { get; set; }
        public List<Categories> Categories { get; set; }
    }
}
