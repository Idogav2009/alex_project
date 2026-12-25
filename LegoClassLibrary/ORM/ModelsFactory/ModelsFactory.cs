namespace LegoClassLibrary.ORM.Factory
{
    /// <summary>
    /// Holds all the creators.
    /// Each creator is made once, on first use.
    /// </summary>
    public class ModelsFactory
    {
        private UsersCreator? usersCreator;
        private CategoriesCreator? categoriesCreator;
        private ProductsCreator? productsCreator;
        private CartItemCreator? cartItemCreator;
        private OrdersCreator? ordersCreator;
        private OrderItemsCreator? orderItemsCreator;
        private OrderStatusCreator? orderStatusCreator;

        public UsersCreator UsersCreator => usersCreator ??= new UsersCreator();
        public CategoriesCreator CategoriesCreator => categoriesCreator ??= new CategoriesCreator();
        public ProductsCreator ProductsCreator => productsCreator ??= new ProductsCreator();
        public CartItemCreator CartItemCreator => cartItemCreator ??= new CartItemCreator(ProductsCreator);
        public OrdersCreator OrdersCreator => ordersCreator ??= new OrdersCreator();
        public OrderItemsCreator OrderItemsCreator => orderItemsCreator ??= new OrderItemsCreator();
        public OrderStatusCreator OrderStatusCreator => orderStatusCreator ??= new OrderStatusCreator();
    }
}
