using LegoClassLibrary.Models;

namespace LegoClassLibrary.ViewModels.Admin
{
    // Screen 12: products list and search.
    public class ProductsManagementViewModel
    {
        public List<Products> Products { get; set; }
        public List<Categories> Categories { get; set; }
        public string SearchText { get; set; } = string.Empty;
    }
}
