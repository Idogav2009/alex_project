using System.Data;
using LegoClassLibrary.Models;

namespace LegoClassLibrary.ORM.Factory
{
    /// <summary>
    /// אם השאילתה עשתה JOIN עם Products (יש עמודה ProductName) – ממלא גם את CartItem.Product.
    /// </summary>
    public class CartItemCreator : ICreator<CartItem>
    {
        private readonly ProductsCreator productsCreator;

        public CartItemCreator(ProductsCreator productsCreator)
        {
            this.productsCreator = productsCreator;
        }

        public CartItem CreateModel(IDataReader dataReader)
        {
            CartItem item = new CartItem
            {
                CartItemId = dataReader.GetIntValue("CartItemId"),
                UserId = dataReader.GetIntValue("UserId"),
                ProductId = dataReader.GetIntValue("ProductId"),
                Quantity = dataReader.GetIntValue("Quantity")
            };

            if (dataReader.HasColumn("ProductName"))
            {
                item.Product = productsCreator.CreateModel(dataReader);
                item.Product.productId = item.ProductId;
            }
            return item;
        }
    }
}
