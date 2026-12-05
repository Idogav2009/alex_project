using LegoClassLibrary.Models;

namespace LegoClassLibrary.ViewModels.Admin
{
    /// <summary>
    /// מסך ניהול מוצרים (12): רשימת המוצרים, הקטגוריות (להצגת שם הקטגוריה) וטקסט החיפוש.
    /// </summary>
    public class ProductsManagementViewModel
    {
        public List<Products> Products { get; set; }
        public List<Categories> Categories { get; set; }
        public string SearchText { get; set; } = string.Empty;
    }
}
