using System.Data;
using LegoClassLibrary.Models;

namespace LegoClassLibrary.ORM.Factory
{
    public class ProductsCreator : ICreator<Products>
    {
        public Products CreateModel(IDataReader dataReader)
        {
            return new Products
            {
                productId = dataReader.GetIntValue("productID"),
                categoryId = dataReader.GetIntValue("categoryId"),
                ProductName = dataReader.GetStringValue("ProductName"),
                Price = dataReader.GetDecimalValue("Price"),
                StoceQuantity = dataReader.GetIntValue("StoceQuantity"),
                ImageUrl = dataReader.GetStringValue("ImageUrl")
            };
        }
    }
}
