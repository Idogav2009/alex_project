using System.Data;
using LegoClassLibrary.Models;

namespace LegoClassLibrary.DAL
{
    /// <summary>
    /// שאילתות על טבלת CartItem (עגלת קניות של לקוח רשום).
    /// מסכים: 6 עגלה, 7 תשלום.
    /// בכל שאילתה יש תנאי UserId כדי שלקוח לא יוכל לגעת בעגלה של לקוח אחר.
    /// </summary>
    public static class CartDAL
    {
        /// <summary>ממיר שורה מ-JOIN של CartItem + Products לאובייקט CartItem עם Product מלא.</summary>
        private static CartItem MapCartItemWithProduct(IDataRecord r)
        {
            return new CartItem
            {
                CartItemId = DBHelper.GetInt(r, "CartItemId"),
                UserId = DBHelper.GetInt(r, "UserId"),
                ProductId = DBHelper.GetInt(r, "ProductId"),
                Quantity = DBHelper.GetInt(r, "Quantity"),
                Product = new Products
                {
                    productId = DBHelper.GetInt(r, "ProductId"),
                    categoryId = DBHelper.GetInt(r, "categoryId"),
                    ProductName = DBHelper.GetString(r, "ProductName"),
                    Price = DBHelper.GetDecimal(r, "Price"),
                    StoceQuantity = DBHelper.GetInt(r, "StoceQuantity"),
                    ImageUrl = DBHelper.GetString(r, "ImageUrl")
                }
            };
        }

        /// <summary>6.1 – תכולת העגלה של הלקוח, כולל פרטי כל מוצר (JOIN).</summary>
        public static List<CartItem> GetCartItems(int userId)
        {
            string sql = "SELECT ci.CartItemId, ci.UserId, ci.ProductId, ci.Quantity, " +
                         "p.categoryId, p.ProductName, p.Price, p.StoceQuantity, p.ImageUrl " +
                         "FROM CartItem AS ci INNER JOIN Products AS p ON ci.ProductId = p.productID " +
                         "WHERE ci.UserId = ?";
            return DBHelper.ExecuteList(sql, MapCartItemWithProduct, userId);
        }

        /// <summary>6.2 – סכום העגלה.</summary>
        public static decimal GetCartTotal(int userId)
        {
            string sql = "SELECT SUM(ci.Quantity * p.Price) AS CartTotal " +
                         "FROM CartItem AS ci INNER JOIN Products AS p ON ci.ProductId = p.productID " +
                         "WHERE ci.UserId = ?";
            object? result = DBHelper.ExecuteScalar(sql, userId);
            return result == null ? 0 : Convert.ToDecimal(result);
        }

        /// <summary>6.3 – האם המוצר כבר בעגלה (null אם לא).</summary>
        public static CartItem? GetCartItemByProduct(int userId, int productId)
        {
            string sql = "SELECT CartItemId, UserId, ProductId, Quantity FROM CartItem WHERE UserId = ? AND ProductId = ?";
            return DBHelper.ExecuteSingle(sql, r => new CartItem
            {
                CartItemId = DBHelper.GetInt(r, "CartItemId"),
                UserId = DBHelper.GetInt(r, "UserId"),
                ProductId = DBHelper.GetInt(r, "ProductId"),
                Quantity = DBHelper.GetInt(r, "Quantity")
            }, userId, productId);
        }

        /// <summary>
        /// 6.5 – הוספת מוצר לעגלה, כולל בדיקת מלאי (6.4).
        /// אם המוצר כבר בעגלה – מגדילים את הכמות (6.6). מחזיר false אם אין מספיק במלאי.
        /// </summary>
        public static bool AddToCart(int userId, int productId, int quantity)
        {
            CartItem? existing = GetCartItemByProduct(userId, productId);
            int newQuantity = (existing?.Quantity ?? 0) + quantity;

            if (ProductsDAL.GetProductStock(productId) < newQuantity)
                return false;

            if (existing != null)
                return UpdateCartQuantity(existing.CartItemId, userId, newQuantity);

            string sql = "INSERT INTO CartItem (UserId, ProductId, Quantity) VALUES (?, ?, ?)";
            return DBHelper.ExecuteNonQuery(sql, userId, productId, quantity) > 0;
        }

        /// <summary>6.6 – עדכון כמות של מוצר בעגלה.</summary>
        public static bool UpdateCartQuantity(int cartItemId, int userId, int quantity)
        {
            string sql = "UPDATE CartItem SET Quantity = ? WHERE CartItemId = ? AND UserId = ?";
            return DBHelper.ExecuteNonQuery(sql, quantity, cartItemId, userId) > 0;
        }

        /// <summary>6.7 – הסרת מוצר מהעגלה.</summary>
        public static bool RemoveFromCart(int cartItemId, int userId)
        {
            return DBHelper.ExecuteNonQuery("DELETE FROM CartItem WHERE CartItemId = ? AND UserId = ?", cartItemId, userId) > 0;
        }

        /// <summary>7.2 – מוצרים בעגלה שאין מהם מספיק במלאי (רשימה ריקה = אפשר להמשיך לתשלום).</summary>
        public static List<CartItem> GetOutOfStockCartItems(int userId)
        {
            string sql = "SELECT ci.CartItemId, ci.UserId, ci.ProductId, ci.Quantity, " +
                         "p.categoryId, p.ProductName, p.Price, p.StoceQuantity, p.ImageUrl " +
                         "FROM CartItem AS ci INNER JOIN Products AS p ON ci.ProductId = p.productID " +
                         "WHERE ci.UserId = ? AND ci.Quantity > p.StoceQuantity";
            return DBHelper.ExecuteList(sql, MapCartItemWithProduct, userId);
        }

        /// <summary>7.7 – ריקון העגלה (מחוץ לתהליך התשלום, למשל כפתור "רוקן עגלה").</summary>
        public static bool ClearCart(int userId)
        {
            return DBHelper.ExecuteNonQuery("DELETE FROM CartItem WHERE UserId = ?", userId) > 0;
        }
    }
}
