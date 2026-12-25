using LegoClassLibrary.Models;

namespace LegoClassLibrary.ViewModels.Admin
{
    /// <summary>
    /// Screen 12: products list and search.
    /// </summary>
    public class ProductsManagementViewModel
    {
        public List<Products> Products { get; set; }
        public List<Categories> Categories { get; set; }
        public string SearchText { get; set; } = string.Empty;
    }
}
