using System.Data;
using LegoClassLibrary.Models;

namespace LegoClassLibrary.ORM.Factory
{
    public class OrderItemsCreator : ICreator<OrderItems>
    {
        public OrderItems CreateModel(IDataReader dataReader)
        {
            return new OrderItems
            {
                OrderId = dataReader.GetIntValue("OrderId"),
                ProductId = dataReader.GetIntValue("ProductId"),
                Quantity = dataReader.GetIntValue("Quantity"),
                UnitPrice = dataReader.GetDecimalValue("UnitPrice")
            };
        }
    }
}
