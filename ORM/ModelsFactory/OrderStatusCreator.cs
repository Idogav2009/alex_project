using System.Data;
using LegoClassLibrary.Models;

namespace LegoClassLibrary.ORM.Factory
{
    public class OrderStatusCreator : ICreator<OrderStatus>
    {
        public OrderStatus CreateModel(IDataReader dataReader)
        {
            return new OrderStatus
            {
                OrderStatusId = dataReader.GetIntValue("OrderStatusId"),
                OrderStatusName = dataReader.GetStringValue("OrderStatusName")
            };
        }
    }
}
