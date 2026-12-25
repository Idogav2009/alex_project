using LegoClassLibrary.Models;
using LegoClassLibrary.ORM.DataAccess;
using LegoClassLibrary.ORM.Factory;

namespace LegoClassLibrary.ORM.Repositories
{
    /// <summary>
    /// OrderStatus table. Read only. Screen 15.4.
    /// </summary>
    public class OrderStatusRepository : Repository
    {
        public OrderStatusRepository(IDbContext dbContext, ModelsFactory modelsFactory) : base(dbContext, modelsFactory) { }

        /// <summary>15.4 - All statuses.</summary>
        public List<OrderStatus> GetAll()
        {
            return ReadList("SELECT OrderStatusId, OrderStatusName FROM OrderStatus ORDER BY OrderStatusId",
                            modelsFactory.OrderStatusCreator);
        }

        public OrderStatus? GetById(int id)
        {
            dbContext.AddParameter("@OrderStatusId", id);
            return ReadSingle("SELECT OrderStatusId, OrderStatusName FROM OrderStatus WHERE OrderStatusId = @OrderStatusId",
                              modelsFactory.OrderStatusCreator);
        }
    }
}
