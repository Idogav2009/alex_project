using LegoClassLibrary.Models;
using LegoClassLibrary.ORM.DataAccess;
using LegoClassLibrary.ORM.Factory;

namespace LegoClassLibrary.ORM.Repositories
{
    // OrderItems table. It has two keys, so it does not use IRepository.
    // Screens: 7.5, 8.2, 9.2, 9.4, 15.3.
    public class OrderItemsRepository : Repository
    {
        private const string Columns = "OrderId, ProductId, Quantity, UnitPrice";

        public OrderItemsRepository(IDbContext dbContext, ModelsFactory modelsFactory) : base(dbContext, modelsFactory) { }

        public bool Create(OrderItems model)
        {
            dbContext.AddParameter("@OrderId", model.OrderId);
            dbContext.AddParameter("@ProductId", model.ProductId);
            dbContext.AddParameter("@Quantity", model.Quantity);
            dbContext.AddParameter("@UnitPrice", model.UnitPrice);
            return dbContext.Insert("INSERT INTO OrderItems (OrderId, ProductId, Quantity, UnitPrice) " +
                                    "VALUES (@OrderId, @ProductId, @Quantity, @UnitPrice)") > 0;
        }

        // 7.5 - Copies the cart to the order. Returns the number of added rows.
        public int CreateFromCart(int orderId, int userId)
        {
            dbContext.AddParameter("@OrderId", orderId);
            dbContext.AddParameter("@UserId", userId);
            return dbContext.Insert("INSERT INTO OrderItems (OrderId, ProductId, Quantity, UnitPrice) " +
                                    "SELECT @OrderId, ci.ProductId, ci.Quantity, p.Price " +
                                    "FROM CartItem AS ci INNER JOIN Products AS p ON ci.ProductId = p.productID " +
                                    "WHERE ci.UserId = @UserId");
        }

        // 15.3 - Items of an order (for admin).
        public List<OrderItems> GetByOrder(int orderId)
        {
            dbContext.AddParameter("@OrderId", orderId);
            return ReadList($"SELECT {Columns} FROM OrderItems WHERE OrderId = @OrderId", modelsFactory.OrderItemsCreator);
        }

        // 8.2 / 9.2 - Items of the customer's order.
        public List<OrderItems> GetByOrderForUser(int orderId, int userId)
        {
            dbContext.AddParameter("@OrderId", orderId);
            dbContext.AddParameter("@UserId", userId);
            return ReadList("SELECT oi.OrderId, oi.ProductId, oi.Quantity, oi.UnitPrice " +
                            "FROM OrderItems AS oi INNER JOIN Orders AS o ON oi.OrderId = o.OrderId " +
                            "WHERE oi.OrderId = @OrderId AND o.UserId = @UserId", modelsFactory.OrderItemsCreator);
        }

        // 9.4 - Items of all the customer's orders.
        public List<OrderItems> GetByUser(int userId)
        {
            dbContext.AddParameter("@UserId", userId);
            return ReadList("SELECT oi.OrderId, oi.ProductId, oi.Quantity, oi.UnitPrice " +
                            "FROM OrderItems AS oi INNER JOIN Orders AS o ON oi.OrderId = o.OrderId " +
                            "WHERE o.UserId = @UserId", modelsFactory.OrderItemsCreator);
        }
    }
}
