using System.Data;
using System.Data.OleDb;
using LegoClassLibrary.Models;

namespace LegoClassLibrary.DAL
{
    /// <summary>
    /// שאילתות על טבלאות Orders, OrderItems ו-OrderStatus.
    /// מסכים: 7 תשלום, 8 אישור הזמנה, 9 היסטוריית הזמנות, 11 דשבורד, 15 תור הזמנות (FIFO).
    /// </summary>
    public static class OrdersDAL
    {
        // סטטוסים מטבלת OrderStatus
        public const int StatusPending = 1;
        public const int StatusPaymentApproved = 2;
        public const int StatusProcessing = 3;
        public const int StatusPacking = 4;
        public const int StatusShipped = 5;
        public const int StatusCancelled = 8;
        public const int StatusRefunded = 9;
        public const int StatusOnHold = 10;

        /// <summary>הזמנות "פתוחות" = עוד לא יצאו למשלוח (Pending, Payment Approved, Processing, Packing, On Hold).</summary>
        private const string OpenStatuses = "1, 2, 3, 4, 10";

        private const string OrderColumns = "OrderId, UserId, OrderDate, TotalAmount, ShippingAddress, OrderStatusId";

        private static Orders MapOrder(IDataRecord r)
        {
            return new Orders
            {
                OrderId = DBHelper.GetInt(r, "OrderId"),
                UserId = DBHelper.GetInt(r, "UserId"),
                OrderDate = DBHelper.GetDate(r, "OrderDate"),
                TotalAmount = DBHelper.GetDecimal(r, "TotalAmount"),
                ShippingAddress = DBHelper.GetString(r, "ShippingAddress"),
                OrderStatusId = DBHelper.GetInt(r, "OrderStatusId")
            };
        }

        private static OrderItems MapOrderItem(IDataRecord r)
        {
            return new OrderItems
            {
                OrderId = DBHelper.GetInt(r, "OrderId"),
                ProductId = DBHelper.GetInt(r, "ProductId"),
                Quantity = DBHelper.GetInt(r, "Quantity"),
                UnitPrice = DBHelper.GetDecimal(r, "UnitPrice")
            };
        }

        // ===================== 7. תשלום (Checkout) =====================

        /// <summary>
        /// 7.3–7.7 – ביצוע ההזמנה בטרנזקציה אחת (קוראים לה אחרי שסימולציית התשלום אושרה):
        /// יצירת הזמנה, העתקת שורות העגלה ל-OrderItems, הורדת מלאי וריקון העגלה.
        /// מחזיר את מספר ההזמנה, או 0 אם נכשל (errorMessage מסביר למה). אם שלב נכשל – שום דבר לא נשמר.
        /// </summary>
        public static int PlaceOrder(int userId, string shippingAddress, out string errorMessage)
        {
            errorMessage = string.Empty;

            // 7.2 – בדיקת זמינות מלאי לפני רכישה
            List<CartItem> missing = CartDAL.GetOutOfStockCartItems(userId);
            if (missing.Count > 0)
            {
                errorMessage = "Not enough stock for: " + string.Join(", ", missing.Select(m => m.Product!.ProductName));
                return 0;
            }

            using OleDbConnection conn = DBHelper.GetConnection();
            conn.Open();
            OleDbTransaction tran = conn.BeginTransaction();
            try
            {
                // 6.2 – סכום העגלה ומספר השורות בה
                decimal total;
                int cartRows;
                string totalSql = "SELECT SUM(ci.Quantity * p.Price), COUNT(*) " +
                                  "FROM CartItem AS ci INNER JOIN Products AS p ON ci.ProductId = p.productID " +
                                  "WHERE ci.UserId = ?";
                using (OleDbCommand cmd = DBHelper.CreateCommand(totalSql, conn, tran, userId))
                using (OleDbDataReader r = cmd.ExecuteReader())
                {
                    r.Read();
                    cartRows = Convert.ToInt32(r[1]);
                    total = r[0] == DBNull.Value ? 0 : Convert.ToDecimal(r[0]);
                }
                if (cartRows == 0)
                {
                    tran.Rollback();
                    errorMessage = "The cart is empty";
                    return 0;
                }

                // 7.3 – יצירת ההזמנה (סטטוס 2 = Payment Approved)
                string insertOrderSql = "INSERT INTO Orders (UserId, OrderDate, TotalAmount, ShippingAddress, OrderStatusId) " +
                                        "VALUES (?, Now(), ?, ?, ?)";
                DBHelper.CreateCommand(insertOrderSql, conn, tran, userId, total, shippingAddress, StatusPaymentApproved)
                        .ExecuteNonQuery();

                // 7.4 – מספר ההזמנה שנוצרה
                int orderId = Convert.ToInt32(DBHelper.CreateCommand("SELECT @@IDENTITY", conn, tran).ExecuteScalar());

                // 7.5 – העתקת שורות העגלה לפריטי ההזמנה (במחיר הנוכחי)
                string itemsSql = "INSERT INTO OrderItems (OrderId, ProductId, Quantity, UnitPrice) " +
                                  "SELECT ?, ci.ProductId, ci.Quantity, p.Price " +
                                  "FROM CartItem AS ci INNER JOIN Products AS p ON ci.ProductId = p.productID " +
                                  "WHERE ci.UserId = ?";
                DBHelper.CreateCommand(itemsSql, conn, tran, orderId, userId).ExecuteNonQuery();

                // 7.6 – הורדת המלאי (רק אם עדיין יש מספיק)
                string stockSql = "UPDATE Products INNER JOIN CartItem ON Products.productID = CartItem.ProductId " +
                                  "SET Products.StoceQuantity = Products.StoceQuantity - CartItem.Quantity " +
                                  "WHERE CartItem.UserId = ? AND Products.StoceQuantity >= CartItem.Quantity";
                int updated = DBHelper.CreateCommand(stockSql, conn, tran, userId).ExecuteNonQuery();
                if (updated < cartRows)
                {
                    tran.Rollback();
                    errorMessage = "Stock changed during checkout, please try again";
                    return 0;
                }

                // 7.7 – ריקון העגלה
                DBHelper.CreateCommand("DELETE FROM CartItem WHERE UserId = ?", conn, tran, userId).ExecuteNonQuery();

                tran.Commit();
                return orderId;
            }
            catch (Exception ex)
            {
                tran.Rollback();
                errorMessage = ex.Message;
                return 0;
            }
        }

        // ===================== 8. אישור הזמנה =====================

        /// <summary>8.1 – כותרת הזמנה של הלקוח (null אם ההזמנה לא שלו).</summary>
        public static Orders? GetOrderById(int orderId, int userId)
        {
            string sql = $"SELECT {OrderColumns} FROM Orders WHERE OrderId = ? AND UserId = ?";
            return DBHelper.ExecuteSingle(sql, MapOrder, orderId, userId);
        }

        // ===================== 9. היסטוריית הזמנות =====================

        /// <summary>9.1 – ההזמנות של הלקוח, מהחדשה לישנה.</summary>
        public static List<Orders> GetOrdersByUser(int userId)
        {
            string sql = $"SELECT {OrderColumns} FROM Orders WHERE UserId = ? ORDER BY OrderDate DESC, OrderId DESC";
            return DBHelper.ExecuteList(sql, MapOrder, userId);
        }

        /// <summary>8.2 / 9.2 – פריטי הזמנה של הלקוח (ה-JOIN עם Orders מוודא שההזמנה שלו).</summary>
        public static List<OrderItems> GetOrderItems(int orderId, int userId)
        {
            string sql = "SELECT oi.OrderId, oi.ProductId, oi.Quantity, oi.UnitPrice " +
                         "FROM OrderItems AS oi INNER JOIN Orders AS o ON oi.OrderId = o.OrderId " +
                         "WHERE oi.OrderId = ? AND o.UserId = ?";
            return DBHelper.ExecuteList(sql, MapOrderItem, orderId, userId);
        }

        /// <summary>9.4 – כל פריטי ההזמנות של הלקוח (לרשימת OrderItems ב-OrderHistoryViewModel).</summary>
        public static List<OrderItems> GetAllOrderItemsByUser(int userId)
        {
            string sql = "SELECT oi.OrderId, oi.ProductId, oi.Quantity, oi.UnitPrice " +
                         "FROM OrderItems AS oi INNER JOIN Orders AS o ON oi.OrderId = o.OrderId " +
                         "WHERE o.UserId = ?";
            return DBHelper.ExecuteList(sql, MapOrderItem, userId);
        }

        // ===================== 11. דשבורד =====================

        /// <summary>11.2 – מספר ההזמנות הפתוחות.</summary>
        public static int CountOpenOrders()
        {
            return Convert.ToInt32(DBHelper.ExecuteScalar($"SELECT COUNT(*) FROM Orders WHERE OrderStatusId IN ({OpenStatuses})"));
        }

        /// <summary>11.4 – סך ההכנסות (ללא הזמנות שבוטלו / הוחזרו).</summary>
        public static decimal GetTotalRevenue()
        {
            object? result = DBHelper.ExecuteScalar(
                "SELECT SUM(TotalAmount) FROM Orders WHERE OrderStatusId NOT IN (?, ?)", StatusCancelled, StatusRefunded);
            return result == null ? 0 : Convert.ToDecimal(result);
        }

        /// <summary>11.5 – הזמנות חדשות מאז הבדיקה האחרונה (ה-WPF קורא לזה ברקע כל כמה שניות).</summary>
        public static Task<List<Orders>> GetNewOrdersAsync(int lastSeenOrderId)
        {
            return Task.Run(() =>
            {
                string sql = $"SELECT {OrderColumns} FROM Orders WHERE OrderId > ? ORDER BY OrderId";
                return DBHelper.ExecuteList(sql, MapOrder, lastSeenOrderId);
            });
        }

        // ===================== 15. תור הזמנות (FIFO) =====================

        /// <summary>15.1 – תור ההזמנות הפתוחות לפי סדר הגעה: הראשונה שנכנסה – הראשונה שמטופלת.</summary>
        public static Queue<Orders> GetOpenOrdersQueue()
        {
            string sql = $"SELECT {OrderColumns} FROM Orders WHERE OrderStatusId IN ({OpenStatuses}) " +
                         "ORDER BY OrderDate ASC, OrderId ASC";
            return new Queue<Orders>(DBHelper.ExecuteList(sql, MapOrder));
        }

        /// <summary>15.2 – ההזמנה הבאה בתור (null אם התור ריק).</summary>
        public static Orders? GetNextOrderInQueue()
        {
            string sql = $"SELECT TOP 1 {OrderColumns} FROM Orders WHERE OrderStatusId IN ({OpenStatuses}) " +
                         "ORDER BY OrderDate ASC, OrderId ASC";
            return DBHelper.ExecuteSingle(sql, MapOrder);
        }

        /// <summary>15.3 – פריטי הזמנה למנהל (בלי בדיקת בעלות).</summary>
        public static List<OrderItems> GetOrderItemsForAdmin(int orderId)
        {
            string sql = "SELECT OrderId, ProductId, Quantity, UnitPrice FROM OrderItems WHERE OrderId = ?";
            return DBHelper.ExecuteList(sql, MapOrderItem, orderId);
        }

        /// <summary>15.4 – כל הסטטוסים (ל-ComboBox ולהצגת שם הסטטוס).</summary>
        public static List<OrderStatus> GetAllOrderStatuses()
        {
            string sql = "SELECT OrderStatusId, OrderStatusName FROM OrderStatus ORDER BY OrderStatusId";
            return DBHelper.ExecuteList(sql, r => new OrderStatus
            {
                OrderStatusId = DBHelper.GetInt(r, "OrderStatusId"),
                OrderStatusName = DBHelper.GetString(r, "OrderStatusName").Trim()
            });
        }

        /// <summary>15.5 – עדכון סטטוס הזמנה (למשל 4 = Packing, 5 = Shipped).</summary>
        public static bool UpdateOrderStatus(int orderId, int orderStatusId)
        {
            return DBHelper.ExecuteNonQuery("UPDATE Orders SET OrderStatusId = ? WHERE OrderId = ?", orderStatusId, orderId) > 0;
        }

        /// <summary>15.6 – ביטול הזמנה: החזרת הכמויות למלאי + סטטוס Cancelled, בטרנזקציה אחת.</summary>
        public static bool CancelOrder(int orderId)
        {
            using OleDbConnection conn = DBHelper.GetConnection();
            conn.Open();
            OleDbTransaction tran = conn.BeginTransaction();
            try
            {
                // רק הזמנה שעוד לא בוטלה / הוחזרה
                int changed = DBHelper.CreateCommand(
                    "UPDATE Orders SET OrderStatusId = ? WHERE OrderId = ? AND OrderStatusId NOT IN (?, ?)",
                    conn, tran, StatusCancelled, orderId, StatusCancelled, StatusRefunded).ExecuteNonQuery();
                if (changed == 0)
                {
                    tran.Rollback();
                    return false;
                }

                string restoreSql = "UPDATE Products INNER JOIN OrderItems ON Products.productID = OrderItems.ProductId " +
                                    "SET Products.StoceQuantity = Products.StoceQuantity + OrderItems.Quantity " +
                                    "WHERE OrderItems.OrderId = ?";
                DBHelper.CreateCommand(restoreSql, conn, tran, orderId).ExecuteNonQuery();

                tran.Commit();
                return true;
            }
            catch
            {
                tran.Rollback();
                throw;
            }
        }

        /// <summary>15.7 – הזמנות לפי סטטוס (כולל כאלה שכבר נשלחו).</summary>
        public static List<Orders> GetOrdersByStatus(int orderStatusId)
        {
            string sql = $"SELECT {OrderColumns} FROM Orders WHERE OrderStatusId = ? ORDER BY OrderDate DESC";
            return DBHelper.ExecuteList(sql, MapOrder, orderStatusId);
        }
    }
}
