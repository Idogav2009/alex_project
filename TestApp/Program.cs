using System.Net;
using System.Net.Http.Json;
using LegoClassLibrary.Models;
using LegoClassLibrary.ORM.DataAccess;
using LegoClassLibrary.ORM.Repositories;
using LegoClassLibrary.Security;
using LegoClassLibrary.ViewModels.Admin;
using LegoClassLibrary.ViewModels.Customer;

// Access works only on Windows
[assembly: System.Runtime.Versioning.SupportedOSPlatform("windows")]

namespace TestApp
{
    // Checks that the whole project works: database, ORM and Web Service.
    // Runs on a copy of the database, so the real data does not change.
    public class Program
    {
        private const string Address = "http://localhost:5999";
        private const string Password = "test1234";

        private static int passed = 0;
        private static int failed = 0;

        public static async Task Main(string[] args)
        {
            string dbCopy = CopyDatabase();
            OledbContext.SetDatabasePath(dbCopy);

            try
            {
                TestOrm();
                await StartWebService(dbCopy);
                await TestGuest();
                int orderId = await TestRegistered();
                await TestAdmin(orderId);
            }
            catch (Exception ex)
            {
                Check("Stopped by an error: " + ex.Message, false);
            }

            Title("Result");
            Console.WriteLine($"Passed: {passed}, Failed: {failed}");
            Console.WriteLine(failed == 0 ? "Everything works!" : "Something is wrong, look for [FAIL]");
            Environment.ExitCode = failed == 0 ? 0 : 1;

            if (!Console.IsInputRedirected)
            {
                Console.WriteLine("Press Enter to exit");
                Console.ReadLine();
            }
        }

        // ---------- ORM ----------

        private static void TestOrm()
        {
            Title("Database and ORM");
            using RepositoryUOW uow = new RepositoryUOW();

            List<Products> products = uow.ProductsRepository.GetAll();
            foreach (Products p in products)
                Console.WriteLine($"  {p.productId,3}  {p.ProductName,-45} {p.Price,8}$  stock: {p.StoceQuantity}");

            Check("Read products", products.Count > 0);
            Check("Read categories", uow.CategoriesRepository.GetAll().Count > 0);
            Check("Read users", uow.UsersRepository.GetAll().Count > 0);
            Check("Read order statuses", uow.OrderStatusRepository.GetAll().Count > 0);

            Categories category = new Categories { CategoryName = "Test category", Description = "Test" };
            Check("Add a category", uow.CategoriesRepository.Create(category));
            category.Description = "Changed";
            Check("Update a category", uow.CategoriesRepository.Update(category)
                && uow.CategoriesRepository.GetById(category.CategoryId)!.Description == "Changed");
            Check("Delete a category", uow.CategoriesRepository.Delete(category.CategoryId)
                && uow.CategoriesRepository.GetById(category.CategoryId) == null);

            // an admin for the next tests
            Check("Add an admin", uow.UsersRepository.Create(new Users
            {
                UserName = "testadmin",
                Email = "admin@test.com",
                PasswordHash = PasswordHasher.Hash(Password),
                FullName = "Test Admin",
                Phone = "0501234567",
                IsAdmin = true
            }));
        }

        // ---------- Guest: screens 1-3 ----------

        private static async Task TestGuest()
        {
            Title("Guest");
            using HttpClient client = NewClient();

            ProductCatalogViewModel? catalog = await client.GetFromJsonAsync<ProductCatalogViewModel>("Guest/GetProductCatalog");
            Check("1. Catalog", catalog!.Products.Count > 0 && catalog.Categories.Count > 0);

            Products first = catalog.Products[0];
            catalog = await client.GetFromJsonAsync<ProductCatalogViewModel>("Guest/GetProductCatalog?categoryId=" + first.categoryId);
            Check("1. Catalog by category", catalog!.Products.All(p => p.categoryId == first.categoryId));

            ProductDetailsViewModel? details = await client.GetFromJsonAsync<ProductDetailsViewModel>("Guest/GetProductDetails?productId=" + first.productId);
            Check("2. Product details", details!.Product.ProductName == first.ProductName);
            HttpResponseMessage response = await client.GetAsync("Guest/GetProductDetails?productId=-1");
            CheckStatus("2. Product that does not exist", response, HttpStatusCode.NotFound);
            Check("2. Error message is JSON", response.Content.Headers.ContentType?.MediaType == "application/json"
                && await response.Content.ReadFromJsonAsync<string>() == "Product not found");

            RegisterViewModel form = new RegisterViewModel
            {
                UserName = "testuser",
                Email = "user@test.com",
                Password = Password,
                ConfirmPassword = Password,
                FullName = "Test User",
                Phone = "0501234567",
                Address = "Herzl 1"
            };
            CheckStatus("3. Register", await client.PostAsJsonAsync("Guest/Register", form), HttpStatusCode.OK);
            CheckStatus("3. Register with a taken email", await client.PostAsJsonAsync("Guest/Register", form), HttpStatusCode.Conflict);
            CheckStatus("3. Register with an empty form", await client.PostAsJsonAsync("Guest/Register", new RegisterViewModel()), HttpStatusCode.BadRequest);
            CheckStatus("A guest can't see a cart", await client.GetAsync("Registered/Cart"), HttpStatusCode.Unauthorized);
        }

        // ---------- Registered: screens 4-9 ----------

        // Returns the id of the new order.
        private static async Task<int> TestRegistered()
        {
            Title("Registered customer");
            using HttpClient client = NewClient();

            CheckStatus("4. Login with a wrong password", await client.PostAsJsonAsync("Registered/Login",
                new LoginViewModel { Email = "user@test.com", Password = "wrong" }), HttpStatusCode.Unauthorized);
            CheckStatus("4. Login", await client.PostAsJsonAsync("Registered/Login",
                new LoginViewModel { Email = "user@test.com", Password = Password }), HttpStatusCode.OK);

            ProfileViewModel? profile = await client.GetFromJsonAsync<ProfileViewModel>("Registered/Profile");
            Check("5. Profile", profile!.User.UserName == "testuser");
            profile.User.Address = "Herzl 2";
            CheckStatus("5. Save profile", await client.PostAsJsonAsync("Registered/Profile", profile), HttpStatusCode.OK);

            Products product = GetProductInStock();
            CartItem item = new CartItem { ProductId = product.productId, Quantity = 1 };
            CheckStatus("6. Add to cart", await client.PostAsJsonAsync("Registered/Cart", item), HttpStatusCode.OK);
            CheckStatus("6. Add a bad quantity", await client.PostAsJsonAsync("Registered/Cart", new CartItem { ProductId = product.productId, Quantity = 0 }), HttpStatusCode.BadRequest);
            CheckStatus("6. Add more than the stock", await client.PostAsJsonAsync("Registered/Cart", new CartItem { ProductId = product.productId, Quantity = 100 }), HttpStatusCode.Conflict);
            CartViewModel? cart = await client.GetFromJsonAsync<CartViewModel>("Registered/Cart");
            item.CartItemId = cart!.CartItems[0].CartItemId;
            item.Quantity = 2;
            CheckStatus("6. Change quantity", await client.PostAsJsonAsync("Registered/Cart", item), HttpStatusCode.OK);
            cart = await client.GetFromJsonAsync<CartViewModel>("Registered/Cart");
            Check("6. Cart total", cart!.TotalAmount == product.Price * 2);
            CheckStatus("6. Remove from cart", await client.PostAsync("Registered/Cart?deleteId=" + item.CartItemId, null), HttpStatusCode.OK);
            CheckStatus("6. Send an empty request", await client.PostAsync("Registered/Cart", null), HttpStatusCode.BadRequest);
            item.CartItemId = 0;
            await client.PostAsJsonAsync("Registered/Cart", item);

            CheckoutViewModel? checkout = await client.GetFromJsonAsync<CheckoutViewModel>("Registered/Checkout");
            Check("7. Checkout shows the address", checkout!.ShippingAddress == "Herzl 2");
            CheckStatus("7. Pay with a bad card", await client.PostAsJsonAsync("Registered/Checkout", new { shippingAddress = "Herzl 2", cardNumber = "12" }), HttpStatusCode.BadRequest);
            HttpResponseMessage response = await client.PostAsJsonAsync("Registered/Checkout", new
            {
                shippingAddress = "Herzl 2",
                cardNumber = "1111222233334444",
                cardExpiry = "12/30",
                cardCvv = "123"
            });
            CheckStatus("7. Place an order", response, HttpStatusCode.OK);
            int orderId = await response.Content.ReadFromJsonAsync<int>();
            Check("7. Stock went down", GetStock(product.productId) == product.StoceQuantity - 2);

            OrderConfirmationViewModel? order = await client.GetFromJsonAsync<OrderConfirmationViewModel>("Registered/OrderConfirmation?orderId=" + orderId);
            Check("8. Order confirmation", order!.OrderItems.Count == 1 && order.Order.TotalAmount == product.Price * 2);

            // order 1 belongs to another user
            CheckStatus("8. Order of another customer", await client.GetAsync("Registered/OrderConfirmation?orderId=1"), HttpStatusCode.NotFound);

            OrderHistoryViewModel? history = await client.GetFromJsonAsync<OrderHistoryViewModel>("Registered/OrderHistory");
            Check("9. Order history", history!.Orders.Count == 1);
            CheckStatus("A customer can't use admin actions", await client.GetAsync("Admin/Dashboard"), HttpStatusCode.Forbidden);

            CheckStatus("4. Logout", await client.PostAsync("Registered/Login?logout=true", null), HttpStatusCode.OK);
            CheckStatus("4. No access after logout", await client.GetAsync("Registered/Cart"), HttpStatusCode.Unauthorized);
            return orderId;
        }

        // ---------- Admin: screens 10-16 ----------

        private static async Task TestAdmin(int orderId)
        {
            Title("Admin");
            using HttpClient client = NewClient();

            CheckStatus("10. A customer can't log in as admin", await client.PostAsJsonAsync("Admin/Login",
                new AdminLoginViewModel { Email = "user@test.com", Password = Password }), HttpStatusCode.Unauthorized);
            CheckStatus("10. Admin login", await client.PostAsJsonAsync("Admin/Login",
                new AdminLoginViewModel { Email = "admin@test.com", Password = Password }), HttpStatusCode.OK);

            AdminDashboardViewModel? dashboard = await client.GetFromJsonAsync<AdminDashboardViewModel>("Admin/Dashboard");
            Check("11. Dashboard", dashboard!.ProductsCount > 0 && dashboard.OpenOrdersCount > 0);

            // add, change and delete a product
            ProductEditorViewModel? editor = await client.GetFromJsonAsync<ProductEditorViewModel>("Admin/ProductEditor");
            Products product = editor!.Product;
            product.ProductName = "Test product";
            product.categoryId = editor.Categories[0].CategoryId;
            product.Price = 10;
            product.StoceQuantity = 1;
            HttpResponseMessage response = await client.PostAsJsonAsync("Admin/ProductEditor", product);
            CheckStatus("13. Add a product", response, HttpStatusCode.OK);
            product.productId = await response.Content.ReadFromJsonAsync<int>();

            LowStockAlertsViewModel? lowStock = await client.GetFromJsonAsync<LowStockAlertsViewModel>("Admin/LowStock");
            Check("16. Low stock list", lowStock!.LowStockProducts.Any(p => p.productId == product.productId));
            CheckStatus("16. Add stock", await client.PostAsync($"Admin/LowStock?productId={product.productId}&amountToAdd=20", null), HttpStatusCode.OK);
            Check("16. Stock went up", GetStock(product.productId) == 21);

            product.Price = 15;
            CheckStatus("12. Change the price", await client.PostAsJsonAsync("Admin/Products", product), HttpStatusCode.OK);
            ProductsManagementViewModel? products = await client.GetFromJsonAsync<ProductsManagementViewModel>("Admin/Products?searchText=Test product");
            Check("12. Search a product", products!.Products.Count == 1 && products.Products[0].Price == 15);
            CheckStatus("12. Delete a product", await client.PostAsync("Admin/Products?deleteId=" + product.productId, null), HttpStatusCode.OK);

            CategoriesManagementViewModel? categories = await client.GetFromJsonAsync<CategoriesManagementViewModel>("Admin/Categories");
            Check("14. Categories", categories!.Categories.Count > 0);
            response = await client.PostAsJsonAsync("Admin/Categories", new Categories { CategoryName = "Test category", Description = "Test" });
            CheckStatus("14. Add a category", response, HttpStatusCode.OK);
            int categoryId = await response.Content.ReadFromJsonAsync<int>();
            CheckStatus("14. Delete a category", await client.PostAsync("Admin/Categories?deleteId=" + categoryId, null), HttpStatusCode.OK);

            OrdersManagementViewModel? orders = await client.GetFromJsonAsync<OrdersManagementViewModel>("Admin/Orders");
            Check("15. Orders queue", orders!.Orders.Any(o => o.OrderId == orderId));
            OrderItems item = orders.OrderItems.First(i => i.OrderId == orderId);
            int stock = GetStock(item.ProductId);
            CheckStatus("15. Change order status", await client.PostAsync($"Admin/Orders?orderId={orderId}&orderStatusId={OrdersRepository.StatusPacking}", null), HttpStatusCode.OK);
            CheckStatus("15. Cancel an order", await client.PostAsync($"Admin/Orders?orderId={orderId}&orderStatusId={OrdersRepository.StatusCancelled}", null), HttpStatusCode.OK);
            Check("15. Items returned to stock", GetStock(item.ProductId) == stock + item.Quantity);
        }

        // ---------- Help functions ----------

        // Copies the database to a temp folder and returns the new path.
        private static string CopyDatabase()
        {
            DirectoryInfo? dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null)
            {
                string path = Path.Combine(dir.FullName, "LegoClassLibrary", "App_Data", "ido_gav_project.accdb");
                if (File.Exists(path))
                {
                    string copy = Path.Combine(Directory.CreateTempSubdirectory("ActiveGearTest").FullName, "test.accdb");
                    File.Copy(path, copy);
                    return copy;
                }
                dir = dir.Parent;
            }
            throw new FileNotFoundException("Database file not found");
        }

        // Starts the Web Service and waits until it answers.
        private static async Task StartWebService(string dbPath)
        {
            Title("Web Service");
            Task server = Task.Run(() => alex_project.Program.Main(new[]
            {
                "--applicationName", "alex_project", "--urls", Address, "--DatabasePath", dbPath,
                "--Logging:LogLevel:Default", "None", "--Logging:LogLevel:Microsoft.AspNetCore", "None"
            }));

            using HttpClient client = NewClient();
            for (int i = 0; i < 40; i++)
            {
                if (server.IsFaulted)
                    await server;       // shows the real error
                try
                {
                    await client.GetAsync("Guest/GetProductCatalog");
                    Check("Web Service is running", true);
                    return;
                }
                catch (HttpRequestException)
                {
                    await Task.Delay(250);
                }
            }
            throw new Exception("Web Service did not start");
        }

        // Each client has its own cookies, like a different browser.
        private static HttpClient NewClient()
        {
            return new HttpClient { BaseAddress = new Uri(Address + "/api/") };
        }

        private static Products GetProductInStock()
        {
            using RepositoryUOW uow = new RepositoryUOW();
            return uow.ProductsRepository.GetAll().First(p => p.StoceQuantity >= 2);
        }

        private static int GetStock(int productId)
        {
            using RepositoryUOW uow = new RepositoryUOW();
            return uow.ProductsRepository.GetStock(productId);
        }

        private static void Title(string text)
        {
            Console.WriteLine();
            Console.WriteLine("=== " + text + " ===");
        }

        private static void CheckStatus(string name, HttpResponseMessage response, HttpStatusCode expected)
        {
            Check($"{name} ({(int)response.StatusCode})", response.StatusCode == expected);
        }

        private static void Check(string name, bool ok)
        {
            if (ok) passed++; else failed++;
            Console.ForegroundColor = ok ? ConsoleColor.Green : ConsoleColor.Red;
            Console.Write(ok ? "[OK]   " : "[FAIL] ");
            Console.ResetColor();
            Console.WriteLine(name);
        }
    }
}
