using LegoClassLibrary.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LegoClassLibrary.ViewModels.Admin
{
    public class ProductEditorViewModel
    {
        public Products Product { get; set; }
        public List<Categories> Categories { get; set; }
    }
}
