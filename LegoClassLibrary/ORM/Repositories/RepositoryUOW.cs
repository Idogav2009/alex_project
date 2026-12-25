using LegoClassLibrary.Models;
using LegoClassLibrary.ORM.DataAccess;
using LegoClassLibrary.ORM.Factory;

namespace LegoClassLibrary.ORM.Repositories
{
    /// <summary>
    /// Unit of Work: one place to reach all the repositories.
    /// They all share one connection,
    /// so an action on a few tables can run in one transaction.
    ///
    /// Example:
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

        // Each repository is made once, on first use
        public UsersRepository UsersRepository => usersRepository ??= new UsersRepository(dbContext, modelsFactory);
        public CategoriesRepository CategoriesRepository => categoriesRepository ??= new CategoriesRepository(dbContext, modelsFactory);
        public ProductsRepository ProductsRepository => productsRepository ??= new ProductsRepository(dbContext, modelsFactory);
        public CartItemsRepository CartItemsRepository => cartItemsRepository ??= new CartItemsRepository(dbContext, modelsFactory);
        public OrdersRepository OrdersRepository => ordersRepository ??= new OrdersRepository(dbContext, modelsFactory);
        public OrderItemsRepository OrderItemsRepository => orderItemsRepository ??= new OrderItemsRepository(dbContext, modelsFactory);
        public OrderStatusRepository OrderStatusRepository => orderStatusRepository ??= new OrderStatusRepository(dbContext, modelsFactory);

        // ===================== Transaction =====================

        public void BeginTransaction() => dbContext.BeginTransaction();
        public void Commit() => dbContext.Commit();
        public void Rollback() => dbContext.Rollback();

        // ===================== Actions on a few tables =====================

        /// <summary>
        /// 6.3-6.6 - Adds to the cart. If the product is already there, the quantity grows.
        /// Returns false if there is not enough stock.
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
        /// 7.2-7.7 - Places an order in one transaction:
        /// checks stock, creates the order, copies the cart, lowers the stock, empties the cart.
        /// Returns the order id, or 0 if it failed. If it failed nothing is saved.
        /// </summary>
        public int PlaceOrder(int userId, string shippingAddress, out string errorMessage)
        {
            errorMessage = string.Empty;
            BeginTransaction();
            try
            {
                // 7.2 - check stock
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

                // 7.3 + 7.4 - create the order
                Orders order = new Orders
                {
                    UserId = userId,
                    TotalAmount = CartItemsRepository.GetTotal(userId),
                    ShippingAddress = shippingAddress,
                    OrderStatusId = OrdersRepository.StatusPaymentApproved
                };
                OrdersRepository.Create(order);

                // 7.5 - order items
                OrderItemsRepository.CreateFromCart(order.OrderId, userId);

                // 7.6 - lower the stock, cancel all if a product ran out
                if (ProductsRepository.DecreaseStockByCart(userId) < cartRows)
                {
                    Rollback();
                    errorMessage = "Stock changed during checkout, please try again";
                    return 0;
                }

                // 7.7 - empty the cart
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

        /// <summary>15.6 - Cancels an order and returns the items to stock.</summary>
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
