using LegoClassLibrary.Models;
using LegoClassLibrary.ORM.DataAccess;
using LegoClassLibrary.ORM.Factory;

namespace LegoClassLibrary.ORM.Repositories
{
    /// <summary>
    /// CartItem table. Screens: 6 cart, 7 checkout.
    /// Customer queries check UserId, so a customer can't touch another cart.
    /// </summary>
    public class CartItemsRepository : Repository, IRepository<CartItem>
    {
        private const string JoinColumns = "ci.CartItemId, ci.UserId, ci.ProductId, ci.Quantity, " +
                                           "p.categoryId, p.ProductName, p.Price, p.StoceQuantity, p.ImageUrl";
        private const string JoinFrom = "FROM CartItem AS ci INNER JOIN Products AS p ON ci.ProductId = p.productID";

        public CartItemsRepository(IDbContext dbContext, ModelsFactory modelsFactory) : base(dbContext, modelsFactory) { }

        // ---------- CRUD ----------

        /// <summary>6.5 - Adds a row to the cart, without checks.</summary>
        public bool Create(CartItem model)
        {
            dbContext.AddParameter("@UserId", model.UserId);
            dbContext.AddParameter("@ProductId", model.ProductId);
            dbContext.AddParameter("@Quantity", model.Quantity);
            if (dbContext.Insert("INSERT INTO CartItem (UserId, ProductId, Quantity) VALUES (@UserId, @ProductId, @Quantity)") == 0)
                return false;
            model.CartItemId = dbContext.GetLastInsertId();
            return true;
        }

        /// <summary>6.6 - Changes the quantity.</summary>
        public bool Update(CartItem model)
        {
            dbContext.AddParameter("@Quantity", model.Quantity);
            dbContext.AddParameter("@CartItemId", model.CartItemId);
            dbContext.AddParameter("@UserId", model.UserId);
            return dbContext.Update("UPDATE CartItem SET Quantity = @Quantity WHERE CartItemId = @CartItemId AND UserId = @UserId") > 0;
        }

        /// <summary>Deletes a row by id.</summary>
        public bool Delete(int id)
        {
            dbContext.AddParameter("@CartItemId", id);
            return dbContext.Delete("DELETE FROM CartItem WHERE CartItemId = @CartItemId") > 0;
        }

        public CartItem? GetById(int id)
        {
            dbContext.AddParameter("@CartItemId", id);
            return ReadSingle($"SELECT {JoinColumns} {JoinFrom} WHERE ci.CartItemId = @CartItemId", modelsFactory.CartItemCreator);
        }

        public List<CartItem> GetAll()
        {
            return ReadList($"SELECT {JoinColumns} {JoinFrom}", modelsFactory.CartItemCreator);
        }

        // ---------- 6. Cart ----------

        /// <summary>6.1 - The customer's cart, with product details.</summary>
        public List<CartItem> GetByUser(int userId)
        {
            dbContext.AddParameter("@UserId", userId);
            return ReadList($"SELECT {JoinColumns} {JoinFrom} WHERE ci.UserId = @UserId", modelsFactory.CartItemCreator);
        }

        /// <summary>6.2 - Total price of the cart.</summary>
        public decimal GetTotal(int userId)
        {
            dbContext.AddParameter("@UserId", userId);
            return ReadDecimal($"SELECT SUM(ci.Quantity * p.Price) {JoinFrom} WHERE ci.UserId = @UserId");
        }

        /// <summary>Number of rows in the cart.</summary>
        public int CountByUser(int userId)
        {
            dbContext.AddParameter("@UserId", userId);
            return ReadInt("SELECT COUNT(*) FROM CartItem WHERE UserId = @UserId");
        }

        /// <summary>6.3 - Finds a product in the cart.</summary>
        public CartItem? GetByProduct(int userId, int productId)
        {
            dbContext.AddParameter("@UserId", userId);
            dbContext.AddParameter("@ProductId", productId);
            return ReadSingle("SELECT CartItemId, UserId, ProductId, Quantity FROM CartItem " +
                              "WHERE UserId = @UserId AND ProductId = @ProductId", modelsFactory.CartItemCreator);
        }

        /// <summary>6.7 - Removes a product from the cart.</summary>
        public bool RemoveFromCart(int cartItemId, int userId)
        {
            dbContext.AddParameter("@CartItemId", cartItemId);
            dbContext.AddParameter("@UserId", userId);
            return dbContext.Delete("DELETE FROM CartItem WHERE CartItemId = @CartItemId AND UserId = @UserId") > 0;
        }

        // ---------- 7. Checkout ----------

        /// <summary>7.2 - Cart products without enough stock.</summary>
        public List<CartItem> GetOutOfStock(int userId)
        {
            dbContext.AddParameter("@UserId", userId);
            return ReadList($"SELECT {JoinColumns} {JoinFrom} WHERE ci.UserId = @UserId AND ci.Quantity > p.StoceQuantity",
                            modelsFactory.CartItemCreator);
        }

        /// <summary>7.7 - Empties the cart. Returns the number of deleted rows.</summary>
        public int ClearCart(int userId)
        {
            dbContext.AddParameter("@UserId", userId);
            return dbContext.Delete("DELETE FROM CartItem WHERE UserId = @UserId");
        }
    }
}
