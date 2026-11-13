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
    }
}
