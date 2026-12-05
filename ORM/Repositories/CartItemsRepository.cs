using LegoClassLibrary.Models;
using LegoClassLibrary.ORM.DataAccess;
using LegoClassLibrary.ORM.Factory;

namespace LegoClassLibrary.ORM.Repositories
{
    /// <summary>
    /// טבלת CartItem. מסכים: 6 עגלה, 7 תשלום.
    /// בכל שאילתה של לקוח יש תנאי UserId – לקוח לא יכול לגעת בעגלה של לקוח אחר.
    /// </summary>
    public class CartItemsRepository : Repository, IRepository<CartItem>
    {
        private const string JoinColumns = "ci.CartItemId, ci.UserId, ci.ProductId, ci.Quantity, " +
                                           "p.categoryId, p.ProductName, p.Price, p.StoceQuantity, p.ImageUrl";
        private const string JoinFrom = "FROM CartItem AS ci INNER JOIN Products AS p ON ci.ProductId = p.productID";

        public CartItemsRepository(IDbContext dbContext, ModelsFactory modelsFactory) : base(dbContext, modelsFactory) { }

        // ---------- CRUD ----------

        /// <summary>6.5 – הוספת שורה לעגלה (בלי בדיקות; לשימוש רגיל קוראים ל-RepositoryUOW.AddToCart).</summary>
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

        /// <summary>6.6 – עדכון כמות (רק בעגלה של אותו לקוח).</summary>
        public bool Update(CartItem model)
        {
            dbContext.AddParameter("@Quantity", model.Quantity);
            dbContext.AddParameter("@CartItemId", model.CartItemId);
            dbContext.AddParameter("@UserId", model.UserId);
            return dbContext.Update("UPDATE CartItem SET Quantity = @Quantity WHERE CartItemId = @CartItemId AND UserId = @UserId") > 0;
        }

        /// <summary>מחיקת שורה לפי מזהה (למנהל). ללקוח – RemoveFromCart.</summary>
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

        // ---------- 6. עגלה ----------

        /// <summary>6.1 – תכולת העגלה של הלקוח, כולל פרטי המוצר (CartItem.Product).</summary>
        public List<CartItem> GetByUser(int userId)
        {
            dbContext.AddParameter("@UserId", userId);
            return ReadList($"SELECT {JoinColumns} {JoinFrom} WHERE ci.UserId = @UserId", modelsFactory.CartItemCreator);
        }

        /// <summary>6.2 – סכום העגלה.</summary>
        public decimal GetTotal(int userId)
        {
            dbContext.AddParameter("@UserId", userId);
            return ReadDecimal($"SELECT SUM(ci.Quantity * p.Price) {JoinFrom} WHERE ci.UserId = @UserId");
        }

        /// <summary>מספר השורות בעגלה.</summary>
        public int CountByUser(int userId)
        {
            dbContext.AddParameter("@UserId", userId);
            return ReadInt("SELECT COUNT(*) FROM CartItem WHERE UserId = @UserId");
        }

        /// <summary>6.3 – האם המוצר כבר בעגלה.</summary>
        public CartItem? GetByProduct(int userId, int productId)
        {
            dbContext.AddParameter("@UserId", userId);
            dbContext.AddParameter("@ProductId", productId);
            return ReadSingle("SELECT CartItemId, UserId, ProductId, Quantity FROM CartItem " +
                              "WHERE UserId = @UserId AND ProductId = @ProductId", modelsFactory.CartItemCreator);
        }

        /// <summary>6.7 – הסרת מוצר מהעגלה של הלקוח.</summary>
        public bool RemoveFromCart(int cartItemId, int userId)
        {
            dbContext.AddParameter("@CartItemId", cartItemId);
            dbContext.AddParameter("@UserId", userId);
            return dbContext.Delete("DELETE FROM CartItem WHERE CartItemId = @CartItemId AND UserId = @UserId") > 0;
        }

        // ---------- 7. תשלום ----------

        /// <summary>7.2 – מוצרים בעגלה שאין מהם מספיק במלאי.</summary>
        public List<CartItem> GetOutOfStock(int userId)
        {
            dbContext.AddParameter("@UserId", userId);
            return ReadList($"SELECT {JoinColumns} {JoinFrom} WHERE ci.UserId = @UserId AND ci.Quantity > p.StoceQuantity",
                            modelsFactory.CartItemCreator);
        }

        /// <summary>7.7 – ריקון העגלה. מחזיר כמה שורות נמחקו.</summary>
        public int ClearCart(int userId)
        {
            dbContext.AddParameter("@UserId", userId);
            return dbContext.Delete("DELETE FROM CartItem WHERE UserId = @UserId");
        }
    }
}
