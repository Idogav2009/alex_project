namespace LegoClassLibrary.ORM.Factory
{
    /// <summary>
    /// מפעל המודלים: נקודה אחת שמחזיקה את כל ה-Creators.
    /// כל Creator נוצר רק בפעם הראשונה שמבקשים אותו (Lazy) ואז נשמר לשימוש חוזר.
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
