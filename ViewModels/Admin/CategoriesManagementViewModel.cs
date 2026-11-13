using LegoClassLibrary.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LegoClassLibrary.ViewModels.Admin
{
    public class CategoriesManagementViewModel
    {
        public List<Categories> Categories { get; set; }
        public List<Products> Products { get; set; }
    }
}
