using System.Data;

namespace LegoClassLibrary.ORM.Factory
{
    public class OrdersCreator : ICreator<Orders>
    {
        public Orders CreateModel(IDataReader dataReader)
        {
            return new Orders
            {
                OrderId = dataReader.GetIntValue("OrderId"),
                UserId = dataReader.GetIntValue("UserId"),
                OrderDate = dataReader.GetDateValue("OrderDate"),
                TotalAmount = dataReader.GetDecimalValue("TotalAmount"),
                ShippingAddress = dataReader.GetStringValue("ShippingAddress"),
                OrderStatusId = dataReader.GetIntValue("OrderStatusId")
            };
        }
    }
}
