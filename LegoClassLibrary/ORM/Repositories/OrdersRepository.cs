using LegoClassLibrary.ORM.DataAccess;
using LegoClassLibrary.ORM.Factory;

namespace LegoClassLibrary.ORM.Repositories
{
    /// <summary>
    /// Orders table. Screens: 7 checkout, 8 confirmation, 9 history, 11 dashboard, 15 orders queue.
    /// </summary>
    public class OrdersRepository : Repository, IRepository<Orders>
    {
        // Values from the OrderStatus table
        public const int StatusPending = 1;
        public const int StatusPaymentApproved = 2;
        public const int StatusProcessing = 3;
        public const int StatusPacking = 4;
        public const int StatusShipped = 5;
        public const int StatusCancelled = 8;
        public const int StatusRefunded = 9;
        public const int StatusOnHold = 10;

        /// <summary>Open orders = not shipped yet.</summary>
        private const string OpenStatuses = "1, 2, 3, 4, 10";
        private const string Columns = "OrderId, UserId, OrderDate, TotalAmount, ShippingAddress, OrderStatusId";

        public OrdersRepository(IDbContext dbContext, ModelsFactory modelsFactory) : base(dbContext, modelsFactory) { }

        // ---------- CRUD ----------

        /// <summary>7.3 - Adds an order with the current date.</summary>
        public bool Create(Orders model)
        {
            string sql = "INSERT INTO Orders (UserId, OrderDate, TotalAmount, ShippingAddress, OrderStatusId) " +
                         "VALUES (@UserId, Now(), @TotalAmount, @ShippingAddress, @OrderStatusId)";
            dbContext.AddParameter("@UserId", model.UserId);
            dbContext.AddParameter("@TotalAmount", model.TotalAmount);
            dbContext.AddParameter("@ShippingAddress", model.ShippingAddress);
            dbContext.AddParameter("@OrderStatusId", model.OrderStatusId);
            if (dbContext.Insert(sql) == 0)
                return false;
            model.OrderId = dbContext.GetLastInsertId();
            return true;
        }

        /// <summary>Updates the address and status.</summary>
        public bool Update(Orders model)
        {
            dbContext.AddParameter("@ShippingAddress", model.ShippingAddress);
            dbContext.AddParameter("@OrderStatusId", model.OrderStatusId);
            dbContext.AddParameter("@OrderId", model.OrderId);
            return dbContext.Update("UPDATE Orders SET ShippingAddress = @ShippingAddress, OrderStatusId = @OrderStatusId " +
                                    "WHERE OrderId = @OrderId") > 0;
        }

        /// <summary>Deletes an order and its items. Does not change the stock.</summary>
        public bool Delete(int id)
        {
            dbContext.AddParameter("@OrderId", id);
            dbContext.Delete("DELETE FROM OrderItems WHERE OrderId = @OrderId");
            dbContext.AddParameter("@OrderId", id);
            return dbContext.Delete("DELETE FROM Orders WHERE OrderId = @OrderId") > 0;
        }

        /// <summary>Order by id (for admin).</summary>
        public Orders? GetById(int id)
        {
            dbContext.AddParameter("@OrderId", id);
            return ReadSingle($"SELECT {Columns} FROM Orders WHERE OrderId = @OrderId", modelsFactory.OrdersCreator);
        }

        public List<Orders> GetAll()
        {
            return ReadList($"SELECT {Columns} FROM Orders ORDER BY OrderDate DESC", modelsFactory.OrdersCreator);
        }

        // ---------- 8. Confirmation / 9. History ----------

        /// <summary>8.1 - The customer's order, or null if it is not theirs.</summary>
        public Orders? GetByIdForUser(int orderId, int userId)
        {
            dbContext.AddParameter("@OrderId", orderId);
            dbContext.AddParameter("@UserId", userId);
            return ReadSingle($"SELECT {Columns} FROM Orders WHERE OrderId = @OrderId AND UserId = @UserId",
                              modelsFactory.OrdersCreator);
        }

        /// <summary>9.1 - The customer's orders, newest first.</summary>
        public List<Orders> GetByUser(int userId)
        {
            dbContext.AddParameter("@UserId", userId);
            return ReadList($"SELECT {Columns} FROM Orders WHERE UserId = @UserId ORDER BY OrderDate DESC, OrderId DESC",
                            modelsFactory.OrdersCreator);
        }

        // ---------- 11. Dashboard ----------

        /// <summary>11.2 - Number of open orders.</summary>
        public int CountOpen() => ReadInt($"SELECT COUNT(*) FROM Orders WHERE OrderStatusId IN ({OpenStatuses})");

        /// <summary>11.4 - Total income, without cancelled and refunded orders.</summary>
        public decimal GetTotalRevenue()
        {
            dbContext.AddParameter("@Cancelled", StatusCancelled);
            dbContext.AddParameter("@Refunded", StatusRefunded);
            return ReadDecimal("SELECT SUM(TotalAmount) FROM Orders WHERE OrderStatusId NOT IN (@Cancelled, @Refunded)");
        }

        /// <summary>11.5 - New orders since the last check.</summary>
        public List<Orders> GetNewOrders(int lastSeenOrderId)
        {
            dbContext.AddParameter("@LastSeenOrderId", lastSeenOrderId);
            return ReadList($"SELECT {Columns} FROM Orders WHERE OrderId > @LastSeenOrderId ORDER BY OrderId",
                            modelsFactory.OrdersCreator);
        }

        // ---------- 15. Orders queue (FIFO) ----------

        /// <summary>15.1 - Open orders, oldest first.</summary>
        public Queue<Orders> GetOpenOrdersQueue()
        {
            return new Queue<Orders>(ReadList($"SELECT {Columns} FROM Orders WHERE OrderStatusId IN ({OpenStatuses}) " +
                                              "ORDER BY OrderDate ASC, OrderId ASC", modelsFactory.OrdersCreator));
        }

        /// <summary>15.2 - The next order in the queue.</summary>
        public Orders? GetNextInQueue()
        {
            return ReadSingle($"SELECT TOP 1 {Columns} FROM Orders WHERE OrderStatusId IN ({OpenStatuses}) " +
                              "ORDER BY OrderDate ASC, OrderId ASC", modelsFactory.OrdersCreator);
        }

        /// <summary>15.5 - Changes the status.</summary>
        public bool UpdateStatus(int orderId, int orderStatusId)
        {
            dbContext.AddParameter("@OrderStatusId", orderStatusId);
            dbContext.AddParameter("@OrderId", orderId);
            return dbContext.Update("UPDATE Orders SET OrderStatusId = @OrderStatusId WHERE OrderId = @OrderId") > 0;
        }

        /// <summary>15.6 - Marks the order as cancelled, if it was not cancelled or refunded.</summary>
        public bool MarkCancelled(int orderId)
        {
            dbContext.AddParameter("@Cancelled", StatusCancelled);
            dbContext.AddParameter("@OrderId", orderId);
            dbContext.AddParameter("@Cancelled2", StatusCancelled);
            dbContext.AddParameter("@Refunded", StatusRefunded);
            return dbContext.Update("UPDATE Orders SET OrderStatusId = @Cancelled " +
                                    "WHERE OrderId = @OrderId AND OrderStatusId NOT IN (@Cancelled2, @Refunded)") > 0;
        }

        /// <summary>15.7 - Orders by status.</summary>
        public List<Orders> GetByStatus(int orderStatusId)
        {
            dbContext.AddParameter("@OrderStatusId", orderStatusId);
            return ReadList($"SELECT {Columns} FROM Orders WHERE OrderStatusId = @OrderStatusId ORDER BY OrderDate DESC",
                            modelsFactory.OrdersCreator);
        }
    }
}
