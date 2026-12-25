using LegoClassLibrary.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace LegoClassLibrary.ViewModels.Customer
{
    public class ProductCatalogViewModel
    {
        public List<Products> Products { get; set; }
        public List<Categories> Categories { get; set; }

        // What the user searched for (null = no filter)
        public int? SelectedCategoryId { get; set; }
        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }
        public string SearchText { get; set; } = string.Empty;
    }
}
