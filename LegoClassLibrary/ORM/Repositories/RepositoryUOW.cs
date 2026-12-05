using LegoClassLibrary.Models;
using LegoClassLibrary.ORM.DataAccess;
using LegoClassLibrary.ORM.Factory;

namespace LegoClassLibrary.ORM.Repositories
{
    /// <summary>
    /// Unit of Work – ניהול הגישה לנתונים.
    /// מחזיק חיבור אחד (DbContext) ומפעל מודלים אחד שכל הרפוזיטוריז משתפים,
    /// כך שפעולה שנוגעת בכמה טבלאות יכולה לרוץ בטרנזקציה אחת.
    ///
    /// שימוש:
    ///     using RepositoryUOW uow = new RepositoryUOW();
    ///     List&lt;Products&gt; products = uow.ProductsRepository.GetAll();
    /// </summary>
    public class RepositoryUOW : IDisposable
    {
        private readonly IDbContext dbContext;
        private readonly ModelsFactory modelsFactory;

        private UsersRepository? usersRepository;
        private CategoriesRepository? categoriesRepository;
        private ProductsRepository? productsRepository;
        private CartItemsRepository? cartItemsRepository;
        private OrdersRepository? ordersRepository;
        private OrderItemsRepository? orderItemsRepository;
        private OrderStatusRepository? orderStatusRepository;

        public RepositoryUOW() : this(new OledbContext()) { }

        public RepositoryUOW(IDbContext dbContext)
        {
            this.dbContext = dbContext;
            modelsFactory = new ModelsFactory();
            this.dbContext.OpenConnection();
        }

        // כל רפוזיטורי נוצר רק כשמבקשים אותו בפעם הראשונה (Lazy)
        public UsersRepository UsersRepository => usersRepository ??= new UsersRepository(dbContext, modelsFactory);
        public CategoriesRepository CategoriesRepository => categoriesRepository ??= new CategoriesRepository(dbContext, modelsFactory);
        public ProductsRepository ProductsRepository => productsRepository ??= new ProductsRepository(dbContext, modelsFactory);
        public CartItemsRepository CartItemsRepository => cartItemsRepository ??= new CartItemsRepository(dbContext, modelsFactory);
        public OrdersRepository OrdersRepository => ordersRepository ??= new OrdersRepository(dbContext, modelsFactory);
        public OrderItemsRepository OrderItemsRepository => orderItemsRepository ??= new OrderItemsRepository(dbContext, modelsFactory);
        public OrderStatusRepository OrderStatusRepository => orderStatusRepository ??= new OrderStatusRepository(dbContext, modelsFactory);

        // ===================== טרנזקציה =====================

        public void BeginTransaction() => dbContext.BeginTransaction();
        public void Commit() => dbContext.Commit();
        public void Rollback() => dbContext.Rollback();

        // ===================== פעולות שנוגעות בכמה טבלאות =====================

        /// <summary>
        /// 6.3–6.6 – הוספה לעגלה: אם המוצר כבר בעגלה מגדילים כמות, ובודקים שיש מספיק במלאי.
        /// מחזיר false אם אין מספיק במלאי.
        /// </summary>
        public bool AddToCart(int userId, int productId, int quantity)
        {
            CartItem? existing = CartItemsRepository.GetByProduct(userId, productId);
            int newQuantity = (existing?.Quantity ?? 0) + quantity;

            if (ProductsRepository.GetStock(productId) < newQuantity)
                return false;

            if (existing != null)
            {
                existing.Quantity = newQuantity;
                return CartItemsRepository.Update(existing);
            }
            return CartItemsRepository.Create(new CartItem { UserId = userId, ProductId = productId, Quantity = quantity });
        }

        /// <summary>
        /// 7.2–7.7 – ביצוע הזמנה (אחרי שסימולציית התשלום אושרה), בטרנזקציה אחת:
        /// בדיקת מלאי, יצירת הזמנה, העתקת העגלה ל-OrderItems, הורדת מלאי, ריקון העגלה.
        /// מחזיר את מספר ההזמנה, או 0 אם נכשל (errorMessage מסביר למה). בכישלון שום דבר לא נשמר.
        /// </summary>
        public int PlaceOrder(int userId, string shippingAddress, out string errorMessage)
        {
            errorMessage = string.Empty;
            BeginTransaction();
            try
            {
                // 7.2 – בדיקת זמינות מלאי
                List<CartItem> missing = CartItemsRepository.GetOutOfStock(userId);
                if (missing.Count > 0)
                {
                    Rollback();
                    errorMessage = "Not enough stock for: " + string.Join(", ", missing.Select(m => m.Product!.ProductName));
                    return 0;
                }

                int cartRows = CartItemsRepository.CountByUser(userId);
                if (cartRows == 0)
                {
                    Rollback();
                    errorMessage = "The cart is empty";
                    return 0;
                }

                // 7.3 + 7.4 – יצירת ההזמנה (סטטוס Payment Approved)
                Orders order = new Orders
                {
                    UserId = userId,
                    TotalAmount = CartItemsRepository.GetTotal(userId),
                    ShippingAddress = shippingAddress,
                    OrderStatusId = OrdersRepository.StatusPaymentApproved
                };
                OrdersRepository.Create(order);

                // 7.5 – פריטי ההזמנה
                OrderItemsRepository.CreateFromCart(order.OrderId, userId);

                // 7.6 – הורדת מלאי; אם מוצר אזל בינתיים – ביטול הכל
                if (ProductsRepository.DecreaseStockByCart(userId) < cartRows)
                {
                    Rollback();
                    errorMessage = "Stock changed during checkout, please try again";
                    return 0;
                }

                // 7.7 – ריקון העגלה
                CartItemsRepository.ClearCart(userId);

                Commit();
                return order.OrderId;
            }
            catch (Exception ex)
            {
                Rollback();
                errorMessage = ex.Message;
                return 0;
            }
        }

        /// <summary>15.6 – ביטול הזמנה: סטטוס Cancelled + החזרת הכמויות למלאי, בטרנזקציה אחת.</summary>
        public bool CancelOrder(int orderId)
        {
            BeginTransaction();
            try
            {
                if (!OrdersRepository.MarkCancelled(orderId))
                {
                    Rollback();
                    return false;
                }
                ProductsRepository.RestoreStockForOrder(orderId);
                Commit();
                return true;
            }
            catch
            {
                Rollback();
                throw;
            }
        }

        public void Dispose()
        {
            dbContext.Dispose();
        }
    }
}
