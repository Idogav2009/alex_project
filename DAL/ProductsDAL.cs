using System.Data;
using LegoClassLibrary.Models;
using LegoClassLibrary.ViewModels.Customer;

namespace LegoClassLibrary.DAL
{
    /// <summary>
    /// שאילתות על טבלת Products.
    /// מסכים: 1 קטלוג, 2 פרטי מוצר, 11 דשבורד, 12 ניהול מוצרים, 13 עורך מוצר, 16 מלאי נמוך.
    /// </summary>
    public static class ProductsDAL
    {
        private const string ProductColumns = "productID, categoryId, ProductName, Price, StoceQuantity, ImageUrl";

        private static Products MapProduct(IDataRecord r)
        {
            return new Products
            {
                productId = DBHelper.GetInt(r, "productID"),
                categoryId = DBHelper.GetInt(r, "categoryId"),
                ProductName = DBHelper.GetString(r, "ProductName"),
                Price = DBHelper.GetDecimal(r, "Price"),
                StoceQuantity = DBHelper.GetInt(r, "StoceQuantity"),
                ImageUrl = DBHelper.GetString(r, "ImageUrl")
            };
        }

        // ===================== 1. קטלוג מוצרים =====================

        /// <summary>1.1 / 12.1 – הצגת רשימת המוצרים.</summary>
        public static List<Products> GetAllProducts()
        {
            string sql = $"SELECT {ProductColumns} FROM Products ORDER BY ProductName";
            return DBHelper.ExecuteList(sql, MapProduct);
        }

        /// <summary>1.3 – סינון מוצרים לפי קטגוריה.</summary>
        public static List<Products> GetProductsByCategory(int categoryId)
        {
            string sql = $"SELECT {ProductColumns} FROM Products WHERE categoryId = ? ORDER BY ProductName";
            return DBHelper.ExecuteList(sql, MapProduct, categoryId);
        }

        /// <summary>1.4 – סינון מוצרים לפי טווח מחירים.</summary>
        public static List<Products> GetProductsByPriceRange(decimal minPrice, decimal maxPrice)
        {
            string sql = $"SELECT {ProductColumns} FROM Products WHERE Price BETWEEN ? AND ? ORDER BY Price";
            return DBHelper.ExecuteList(sql, MapProduct, minPrice, maxPrice);
        }

        /// <summary>1.5 – סינון משולב: קטגוריה + טווח מחירים.</summary>
        public static List<Products> GetProductsByCategoryAndPrice(int categoryId, decimal minPrice, decimal maxPrice)
        {
            string sql = $"SELECT {ProductColumns} FROM Products " +
                         "WHERE categoryId = ? AND Price BETWEEN ? AND ? ORDER BY Price";
            return DBHelper.ExecuteList(sql, MapProduct, categoryId, minPrice, maxPrice);
        }

        /// <summary>1.6 / 12.2 – חיפוש מוצר לפי שם (חלק מהשם).</summary>
        public static List<Products> SearchProductsByName(string text)
        {
            string sql = $"SELECT {ProductColumns} FROM Products WHERE ProductName LIKE '%' & ? & '%' ORDER BY ProductName";
            return DBHelper.ExecuteList(sql, MapProduct, text);
        }

        /// <summary>1.7 – המחיר הנמוך והגבוה ביותר (לגבולות מסנן המחיר).</summary>
        public static (decimal Min, decimal Max) GetPriceBounds()
        {
            string sql = "SELECT MIN(Price) AS MinPrice, MAX(Price) AS MaxPrice FROM Products";
            var bounds = DBHelper.ExecuteList(sql, r => (DBHelper.GetDecimal(r, "MinPrice"), DBHelper.GetDecimal(r, "MaxPrice")));
            return bounds.Count > 0 ? bounds[0] : (0, 0);
        }

        // ===================== 2. פרטי מוצר =====================

        /// <summary>2.1 – פרטי המוצר המלאים + הקטגוריה שלו (JOIN). מחזיר null אם המוצר לא קיים.</summary>
        public static ProductDetailsViewModel? GetProductDetails(int productId)
        {
            string sql = "SELECT p.productID, p.categoryId, p.ProductName, p.Price, p.StoceQuantity, p.ImageUrl, " +
                         "c.CategoryName, c.Description " +
                         "FROM Products AS p INNER JOIN Categories AS c ON p.categoryId = c.CategoryId " +
                         "WHERE p.productID = ?";
            return DBHelper.ExecuteSingle(sql, r => new ProductDetailsViewModel
            {
                Product = MapProduct(r),
                Category = new Categories
                {
                    CategoryId = DBHelper.GetInt(r, "categoryId"),
                    CategoryName = DBHelper.GetString(r, "CategoryName"),
                    Description = DBHelper.GetString(r, "Description")
                }
            }, productId);
        }

        /// <summary>2.2 – עד 4 מוצרים נוספים מאותה קטגוריה שיש מהם במלאי.</summary>
        public static List<Products> GetRelatedProducts(int categoryId, int productId)
        {
            string sql = $"SELECT TOP 4 {ProductColumns} FROM Products " +
                         "WHERE categoryId = ? AND productID <> ? AND StoceQuantity > 0 ORDER BY productID DESC";
            return DBHelper.ExecuteList(sql, MapProduct, categoryId, productId);
        }

        // ===================== 6. עגלה =====================

        /// <summary>6.4 – כמות במלאי של מוצר (‎-1 אם המוצר לא קיים).</summary>
        public static int GetProductStock(int productId)
        {
            object? result = DBHelper.ExecuteScalar("SELECT StoceQuantity FROM Products WHERE productID = ?", productId);
            return result == null ? -1 : Convert.ToInt32(result);
        }

        // ===================== 9. היסטוריית הזמנות =====================

        /// <summary>9.3 – המוצרים שהופיעו בהזמנות של הלקוח (לרשימת Products ב-OrderHistoryViewModel).</summary>
        public static List<Products> GetProductsInUserOrders(int userId)
        {
            string sql = "SELECT DISTINCT p.productID, p.categoryId, p.ProductName, p.Price, p.StoceQuantity, p.ImageUrl " +
                         "FROM (Products AS p INNER JOIN OrderItems AS oi ON p.productID = oi.ProductId) " +
                         "INNER JOIN Orders AS o ON oi.OrderId = o.OrderId " +
                         "WHERE o.UserId = ?";
            return DBHelper.ExecuteList(sql, MapProduct, userId);
        }

        // ===================== 11. דשבורד =====================

        /// <summary>11.1 – מספר המוצרים בקטלוג.</summary>
        public static int CountProducts()
        {
            return Convert.ToInt32(DBHelper.ExecuteScalar("SELECT COUNT(*) FROM Products"));
        }

        /// <summary>11.3 / 16.2 – מספר המוצרים שהמלאי שלהם קטן או שווה לסף.</summary>
        public static int CountLowStock(int threshold)
        {
            return Convert.ToInt32(DBHelper.ExecuteScalar("SELECT COUNT(*) FROM Products WHERE StoceQuantity <= ?", threshold));
        }

        // ===================== 12. ניהול מוצרים =====================

        /// <summary>12.3 – עדכון מחיר וכמות במלאי.</summary>
        public static bool UpdatePriceAndStock(int productId, decimal price, int stockQuantity)
        {
            string sql = "UPDATE Products SET Price = ?, StoceQuantity = ? WHERE productID = ?";
            return DBHelper.ExecuteNonQuery(sql, price, stockQuantity, productId) > 0;
        }

        /// <summary>12.4 – האם המוצר הופיע בהזמנה כלשהי (אם כן – אסור למחוק אותו).</summary>
        public static bool IsProductInOrders(int productId)
        {
            return Convert.ToInt32(DBHelper.ExecuteScalar("SELECT COUNT(*) FROM OrderItems WHERE ProductId = ?", productId)) > 0;
        }

        /// <summary>12.5 – מחיקת מוצר: קודם מסירים אותו מהעגלות ואז מוחקים. מחזיר false אם המוצר כבר נמכר.</summary>
        public static bool DeleteProduct(int productId)
        {
            if (IsProductInOrders(productId))
                return false;

            DBHelper.ExecuteNonQuery("DELETE FROM CartItem WHERE ProductId = ?", productId);
            return DBHelper.ExecuteNonQuery("DELETE FROM Products WHERE productID = ?", productId) > 0;
        }

        // ===================== 13. עורך מוצר =====================

        /// <summary>13.2 – טעינת מוצר לעריכה.</summary>
        public static Products? GetProductById(int productId)
        {
            string sql = $"SELECT {ProductColumns} FROM Products WHERE productID = ?";
            return DBHelper.ExecuteSingle(sql, MapProduct, productId);
        }

        /// <summary>13.3 – האם קיים מוצר אחר עם אותו שם (בהוספה מעבירים productId = 0).</summary>
        public static bool IsProductNameExists(string productName, int productId)
        {
            string sql = "SELECT COUNT(*) FROM Products WHERE ProductName = ? AND productID <> ?";
            return Convert.ToInt32(DBHelper.ExecuteScalar(sql, productName, productId)) > 0;
        }

        /// <summary>13.4 – הוספת מוצר חדש. מחזיר את ה-productID החדש.</summary>
        public static int InsertProduct(Products product)
        {
            string sql = "INSERT INTO Products (categoryId, ProductName, Price, StoceQuantity, ImageUrl) VALUES (?, ?, ?, ?, ?)";
            return DBHelper.ExecuteInsertAndGetId(sql,
                product.categoryId, product.ProductName, product.Price, product.StoceQuantity, product.ImageUrl);
        }

        /// <summary>13.5 – עדכון מוצר קיים.</summary>
        public static bool UpdateProduct(Products product)
        {
            string sql = "UPDATE Products SET categoryId = ?, ProductName = ?, Price = ?, StoceQuantity = ?, ImageUrl = ? " +
                         "WHERE productID = ?";
            return DBHelper.ExecuteNonQuery(sql,
                product.categoryId, product.ProductName, product.Price, product.StoceQuantity, product.ImageUrl,
                product.productId) > 0;
        }

        /// <summary>13.6 – העלאה / החלפה של תמונת מוצר (נשמר רק הנתיב).</summary>
        public static bool UpdateProductImage(int productId, string imageUrl)
        {
            return DBHelper.ExecuteNonQuery("UPDATE Products SET ImageUrl = ? WHERE productID = ?", imageUrl, productId) > 0;
        }

        // ===================== 16. מלאי נמוך =====================

        /// <summary>16.1 – מוצרים שדורשים חידוש מלאי (מהנמוך לגבוה).</summary>
        public static List<Products> GetLowStockProducts(int threshold)
        {
            string sql = $"SELECT {ProductColumns} FROM Products WHERE StoceQuantity <= ? ORDER BY StoceQuantity ASC, ProductName";
            return DBHelper.ExecuteList(sql, MapProduct, threshold);
        }

        /// <summary>16.3 – מוצרים שאזלו מהמלאי.</summary>
        public static List<Products> GetOutOfStockProducts()
        {
            string sql = $"SELECT {ProductColumns} FROM Products WHERE StoceQuantity = 0 ORDER BY ProductName";
            return DBHelper.ExecuteList(sql, MapProduct);
        }

        /// <summary>16.4 – חידוש מלאי מהיר (הוספת כמות למלאי הקיים).</summary>
        public static bool AddStock(int productId, int amountToAdd)
        {
            string sql = "UPDATE Products SET StoceQuantity = StoceQuantity + ? WHERE productID = ?";
            return DBHelper.ExecuteNonQuery(sql, amountToAdd, productId) > 0;
        }
    }
}
