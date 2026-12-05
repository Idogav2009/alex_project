using LegoClassLibrary.Models;

namespace LegoClassLibrary.ViewModels.Admin
{
    /// <summary>
    /// מסך התראות מלאי נמוך (16): המוצרים שהמלאי שלהם קטן או שווה לסף.
    /// </summary>
    public class LowStockAlertsViewModel
    {
        public int Threshold { get; set; } = 5;
        public List<Products> LowStockProducts { get; set; }
        public List<Categories> Categories { get; set; }
    }
}
