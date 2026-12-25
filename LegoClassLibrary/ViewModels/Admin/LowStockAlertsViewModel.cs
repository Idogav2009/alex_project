using LegoClassLibrary.Models;

namespace LegoClassLibrary.ViewModels.Admin
{
    /// <summary>
    /// Screen 16: products with low stock.
    /// </summary>
    public class LowStockAlertsViewModel
    {
        public int Threshold { get; set; } = 5;
        public List<Products> LowStockProducts { get; set; }
        public List<Categories> Categories { get; set; }
    }
}
