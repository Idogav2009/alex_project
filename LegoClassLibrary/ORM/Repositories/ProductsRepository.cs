using LegoClassLibrary.Models;
using LegoClassLibrary.ORM.DataAccess;
using LegoClassLibrary.ORM.Factory;
using LegoClassLibrary.ViewModels.Customer;

namespace LegoClassLibrary.ORM.Repositories
{
    /// <summary>
    /// Products table. Screens: 1, 2, 6, 7, 9, 11, 12, 13, 15, 16.
    /// </summary>
    public class ProductsRepository : Repository, IRepository<Products>
    {
        private const string Columns = "productID, categoryId, ProductName, Price, StoceQuantity, ImageUrl";

        public ProductsRepository(IDbContext dbContext, ModelsFactory modelsFactory) : base(dbContext, modelsFactory) { }

        // ---------- CRUD ----------

        /// <summary>13.4 - Adds a product.</summary>
        public bool Create(Products model)
        {
            string sql = "INSERT INTO Products (categoryId, ProductName, Price, StoceQuantity, ImageUrl) " +
                         "VALUES (@CategoryId, @ProductName, @Price, @StockQuantity, @ImageUrl)";
            dbContext.AddParameter("@CategoryId", model.categoryId);
            dbContext.AddParameter("@ProductName", model.ProductName);
            dbContext.AddParameter("@Price", model.Price);
            dbContext.AddParameter("@StockQuantity", model.StoceQuantity);
            dbContext.AddParameter("@ImageUrl", model.ImageUrl);
            if (dbContext.Insert(sql) == 0)
                return false;
            model.productId = dbContext.GetLastInsertId();
            return true;
        }

        /// <summary>13.5 - Updates a product.</summary>
        public bool Update(Products model)
        {
            string sql = "UPDATE Products SET categoryId = @CategoryId, ProductName = @ProductName, Price = @Price, " +
                         "StoceQuantity = @StockQuantity, ImageUrl = @ImageUrl WHERE productID = @ProductId";
            dbContext.AddParameter("@CategoryId", model.categoryId);
            dbContext.AddParameter("@ProductName", model.ProductName);
            dbContext.AddParameter("@Price", model.Price);
            dbContext.AddParameter("@StockQuantity", model.StoceQuantity);
            dbContext.AddParameter("@ImageUrl", model.ImageUrl);
            dbContext.AddParameter("@ProductId", model.productId);
            return dbContext.Update(sql) > 0;
        }

        /// <summary>12.5 - Deletes a product. Returns false if it was already sold.</summary>
        public bool Delete(int id)
        {
            if (IsInOrders(id))
                return false;
            dbContext.AddParameter("@ProductId", id);
            dbContext.Delete("DELETE FROM CartItem WHERE ProductId = @ProductId");
            dbContext.AddParameter("@ProductId", id);
            return dbContext.Delete("DELETE FROM Products WHERE productID = @ProductId") > 0;
        }

        /// <summary>13.2 - Product by id.</summary>
        public Products? GetById(int id)
        {
            dbContext.AddParameter("@ProductId", id);
            return ReadSingle($"SELECT {Columns} FROM Products WHERE productID = @ProductId", modelsFactory.ProductsCreator);
        }

        /// <summary>1.1 / 12.1 - All products.</summary>
        public List<Products> GetAll()
        {
            return ReadList($"SELECT {Columns} FROM Products ORDER BY ProductName", modelsFactory.ProductsCreator);
        }

        // ---------- 1. Catalog ----------

        /// <summary>1.3 - Products in a category.</summary>
        public List<Products> GetByCategory(int categoryId)
        {
            dbContext.AddParameter("@CategoryId", categoryId);
            return ReadList($"SELECT {Columns} FROM Products WHERE categoryId = @CategoryId ORDER BY ProductName",
                            modelsFactory.ProductsCreator);
        }

        /// <summary>1.4 - Products in a price range.</summary>
        public List<Products> GetByPriceRange(decimal minPrice, decimal maxPrice)
        {
            dbContext.AddParameter("@MinPrice", minPrice);
            dbContext.AddParameter("@MaxPrice", maxPrice);
            return ReadList($"SELECT {Columns} FROM Products WHERE Price BETWEEN @MinPrice AND @MaxPrice ORDER BY Price",
                            modelsFactory.ProductsCreator);
        }

        /// <summary>1.5 - Products by category and price.</summary>
        public List<Products> GetByCategoryAndPrice(int categoryId, decimal minPrice, decimal maxPrice)
        {
            dbContext.AddParameter("@CategoryId", categoryId);
            dbContext.AddParameter("@MinPrice", minPrice);
            dbContext.AddParameter("@MaxPrice", maxPrice);
            return ReadList($"SELECT {Columns} FROM Products " +
                            "WHERE categoryId = @CategoryId AND Price BETWEEN @MinPrice AND @MaxPrice ORDER BY Price",
                            modelsFactory.ProductsCreator);
        }

        /// <summary>1.6 / 12.2 - Search by part of the name.</summary>
        public List<Products> SearchByName(string text)
        {
            dbContext.AddParameter("@Text", text);
            return ReadList($"SELECT {Columns} FROM Products WHERE ProductName LIKE '%' & @Text & '%' ORDER BY ProductName",
                            modelsFactory.ProductsCreator);
        }

        /// <summary>1.7 - Lowest and highest price.</summary>
        public (decimal Min, decimal Max) GetPriceBounds()
        {
            using var reader = dbContext.Select("SELECT MIN(Price) AS MinPrice, MAX(Price) AS MaxPrice FROM Products");
            return reader.Read() ? (reader.GetDecimalValue("MinPrice"), reader.GetDecimalValue("MaxPrice")) : (0, 0);
        }

        // ---------- 2. Product details ----------

        /// <summary>2.1 - Product and its category.</summary>
        public ProductDetailsViewModel? GetDetails(int productId)
        {
            string sql = "SELECT p.productID, p.categoryId, p.ProductName, p.Price, p.StoceQuantity, p.ImageUrl, " +
                         "c.CategoryName, c.Description " +   // CategoryId comes from p.categoryId
                         "FROM Products AS p INNER JOIN Categories AS c ON p.categoryId = c.CategoryId " +
                         "WHERE p.productID = @ProductId";
            dbContext.AddParameter("@ProductId", productId);
            using var reader = dbContext.Select(sql);
            if (!reader.Read())
                return null;
            return new ProductDetailsViewModel
            {
                Product = modelsFactory.ProductsCreator.CreateModel(reader),
                Category = modelsFactory.CategoriesCreator.CreateModel(reader)
            };
        }

        /// <summary>2.2 - Up to 4 more products from the same category, in stock.</summary>
        public List<Products> GetRelated(int categoryId, int productId)
        {
            dbContext.AddParameter("@CategoryId", categoryId);
            dbContext.AddParameter("@ProductId", productId);
            return ReadList($"SELECT TOP 4 {Columns} FROM Products " +
                            "WHERE categoryId = @CategoryId AND productID <> @ProductId AND StoceQuantity > 0 " +
                            "ORDER BY productID DESC", modelsFactory.ProductsCreator);
        }

        // ---------- 6. Cart / 7. Checkout ----------

        /// <summary>6.4 - Quantity in stock (-1 if there is no such product).</summary>
        public int GetStock(int productId)
        {
            dbContext.AddParameter("@ProductId", productId);
            object? value = dbContext.SelectScalar("SELECT StoceQuantity FROM Products WHERE productID = @ProductId");
            return value == null ? -1 : Convert.ToInt32(value);
        }

        /// <summary>7.6 - Lowers the stock by the cart. Returns the number of updated products.</summary>
        public int DecreaseStockByCart(int userId)
        {
            dbContext.AddParameter("@UserId", userId);
            return dbContext.Update("UPDATE Products INNER JOIN CartItem ON Products.productID = CartItem.ProductId " +
                                    "SET Products.StoceQuantity = Products.StoceQuantity - CartItem.Quantity " +
                                    "WHERE CartItem.UserId = @UserId AND Products.StoceQuantity >= CartItem.Quantity");
        }

        /// <summary>15.6 - Returns the items of an order to stock.</summary>
        public int RestoreStockForOrder(int orderId)
        {
            dbContext.AddParameter("@OrderId", orderId);
            return dbContext.Update("UPDATE Products INNER JOIN OrderItems ON Products.productID = OrderItems.ProductId " +
                                    "SET Products.StoceQuantity = Products.StoceQuantity + OrderItems.Quantity " +
                                    "WHERE OrderItems.OrderId = @OrderId");
        }

        // ---------- 9. Order history ----------

        /// <summary>9.3 - Products the customer ordered.</summary>
        public List<Products> GetInUserOrders(int userId)
        {
            string sql = "SELECT DISTINCT p.productID, p.categoryId, p.ProductName, p.Price, p.StoceQuantity, p.ImageUrl " +
                         "FROM (Products AS p INNER JOIN OrderItems AS oi ON p.productID = oi.ProductId) " +
                         "INNER JOIN Orders AS o ON oi.OrderId = o.OrderId WHERE o.UserId = @UserId";
            dbContext.AddParameter("@UserId", userId);
            return ReadList(sql, modelsFactory.ProductsCreator);
        }

        // ---------- 11. Dashboard / 12. Products / 16. Low stock ----------

        /// <summary>11.1 - Number of products.</summary>
        public int Count() => ReadInt("SELECT COUNT(*) FROM Products");

        /// <summary>11.3 / 16.2 - Number of products with low stock.</summary>
        public int CountLowStock(int threshold)
        {
            dbContext.AddParameter("@Threshold", threshold);
            return ReadInt("SELECT COUNT(*) FROM Products WHERE StoceQuantity <= @Threshold");
        }

        /// <summary>12.3 - Changes price and stock.</summary>
        public bool UpdatePriceAndStock(int productId, decimal price, int stockQuantity)
        {
            dbContext.AddParameter("@Price", price);
            dbContext.AddParameter("@StockQuantity", stockQuantity);
            dbContext.AddParameter("@ProductId", productId);
            return dbContext.Update("UPDATE Products SET Price = @Price, StoceQuantity = @StockQuantity WHERE productID = @ProductId") > 0;
        }

        /// <summary>12.4 - Checks if the product was ordered.</summary>
        public bool IsInOrders(int productId)
        {
            dbContext.AddParameter("@ProductId", productId);
            return ReadInt("SELECT COUNT(*) FROM OrderItems WHERE ProductId = @ProductId") > 0;
        }

        /// <summary>13.3 - Checks if another product has this name (id 0 for a new one).</summary>
        public bool IsNameExists(string productName, int productId)
        {
            dbContext.AddParameter("@ProductName", productName);
            dbContext.AddParameter("@ProductId", productId);
            return ReadInt("SELECT COUNT(*) FROM Products WHERE ProductName = @ProductName AND productID <> @ProductId") > 0;
        }

        /// <summary>13.6 - Changes the picture.</summary>
        public bool UpdateImage(int productId, string imageUrl)
        {
            dbContext.AddParameter("@ImageUrl", imageUrl);
            dbContext.AddParameter("@ProductId", productId);
            return dbContext.Update("UPDATE Products SET ImageUrl = @ImageUrl WHERE productID = @ProductId") > 0;
        }

        /// <summary>16.1 - Products with low stock, lowest first.</summary>
        public List<Products> GetLowStock(int threshold)
        {
            dbContext.AddParameter("@Threshold", threshold);
            return ReadList($"SELECT {Columns} FROM Products WHERE StoceQuantity <= @Threshold ORDER BY StoceQuantity ASC, ProductName",
                            modelsFactory.ProductsCreator);
        }

        /// <summary>16.3 - Products that are out of stock.</summary>
        public List<Products> GetOutOfStock()
        {
            return ReadList($"SELECT {Columns} FROM Products WHERE StoceQuantity = 0 ORDER BY ProductName",
                            modelsFactory.ProductsCreator);
        }

        /// <summary>16.4 - Adds items to stock.</summary>
        public bool AddStock(int productId, int amountToAdd)
        {
            dbContext.AddParameter("@AmountToAdd", amountToAdd);
            dbContext.AddParameter("@ProductId", productId);
            return dbContext.Update("UPDATE Products SET StoceQuantity = StoceQuantity + @AmountToAdd WHERE productID = @ProductId") > 0;
        }
    }
}
