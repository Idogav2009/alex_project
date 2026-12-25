using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using LegoClassLibrary;
using LegoClassLibrary.Models;
using LegoClassLibrary.ORM.Repositories;
using LegoClassLibrary.Security;
using LegoClassLibrary.ViewModels.Admin;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace alex_project.Controllers
{
    // Admin actions (WPF app). One address for each screen, 10 to 16.
    // Only a logged in admin can use them.
    [ApiController]
    [Route("api/[controller]/[action]")]
    [Authorize(Roles = "Admin")]
    public class AdminController : ControllerBase
    {
        private const int LowStockThreshold = 5;

        // ---------- Screen 10: admin login ----------

        // Admin login. Returns the user id.
        [HttpPost]
        [AllowAnonymous]
        public async Task<ActionResult<int>> Login(AdminLoginViewModel viewModel)
        {
            using RepositoryUOW uow = new RepositoryUOW();

            Users? admin = uow.UsersRepository.GetAdminByEmail(viewModel.Email);
            if (admin == null || !PasswordHasher.Verify(viewModel.Password, admin.PasswordHash))
                return Unauthorized("Wrong email or password");

            ClaimsIdentity identity = new ClaimsIdentity(CookieAuthenticationDefaults.AuthenticationScheme);
            identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, admin.UserId.ToString()));
            identity.AddClaim(new Claim(ClaimTypes.Role, "Admin"));
            await HttpContext.SignInAsync(new ClaimsPrincipal(identity));
            return admin.UserId;
        }

        // ---------- Screen 11: dashboard ----------

        // Summary numbers. Orders has only orders newer than lastSeenOrderId.
        [HttpGet]
        public ActionResult<AdminDashboardViewModel> Dashboard(int lastSeenOrderId = 0)
        {
            using RepositoryUOW uow = new RepositoryUOW();

            List<Orders> newOrders = uow.OrdersRepository.GetNewOrders(lastSeenOrderId);
            return new AdminDashboardViewModel
            {
                Products = uow.ProductsRepository.GetAll(),
                Categories = uow.CategoriesRepository.GetAll(),
                Orders = newOrders,
                OrderItems = newOrders.SelectMany(o => uow.OrderItemsRepository.GetByOrder(o.OrderId)).ToList(),
                ProductsCount = uow.ProductsRepository.Count(),
                OpenOrdersCount = uow.OrdersRepository.CountOpen(),
                LowStockCount = uow.ProductsRepository.CountLowStock(LowStockThreshold),
                TotalRevenue = uow.OrdersRepository.GetTotalRevenue()
            };
        }

        // ---------- Screen 12: products ----------

        [HttpGet]
        public ActionResult<ProductsManagementViewModel> Products(string? searchText)
        {
            using RepositoryUOW uow = new RepositoryUOW();

            return new ProductsManagementViewModel
            {
                Products = string.IsNullOrWhiteSpace(searchText)
                    ? uow.ProductsRepository.GetAll()
                    : uow.ProductsRepository.SearchByName(searchText.Trim()),
                Categories = uow.CategoriesRepository.GetAll(),
                SearchText = searchText ?? string.Empty
            };
        }

        // Changes price and stock. deleteId deletes a product.
        [HttpPost]
        public IActionResult Products(Products? product = null, int deleteId = 0)
        {
            if (deleteId != 0)
                return DeleteProduct(deleteId);
            if (product == null)
                return BadRequest("Product is required");

            using RepositoryUOW uow = new RepositoryUOW();

            if (!uow.ProductsRepository.UpdatePriceAndStock(product.productId, product.Price, product.StoceQuantity))
                return NotFound("Product not found");
            return Ok();
        }

        private IActionResult DeleteProduct(int productId)
        {
            using RepositoryUOW uow = new RepositoryUOW();

            if (uow.ProductsRepository.GetById(productId) == null)
                return NotFound("Product not found");
            if (!uow.ProductsRepository.Delete(productId))
                return Conflict("Product was already ordered and cannot be deleted");
            return Ok();
        }

        // ---------- Screen 13: product editor ----------

        // No productId means an empty form for a new product.
        [HttpGet]
        public ActionResult<ProductEditorViewModel> ProductEditor(int? productId)
        {
            using RepositoryUOW uow = new RepositoryUOW();

            Products? product = productId == null ? new Products() : uow.ProductsRepository.GetById(productId.Value);
            if (product == null)
                return NotFound("Product not found");

            return new ProductEditorViewModel
            {
                Product = product,
                Categories = uow.CategoriesRepository.GetAll()
            };
        }

        // Id 0 adds a new product, other id updates it. Returns the product id.
        [HttpPost]
        public ActionResult<int> ProductEditor(Products product)
        {
            using RepositoryUOW uow = new RepositoryUOW();

            if (uow.CategoriesRepository.GetById(product.categoryId) == null)
                return BadRequest("Category not found");
            if (uow.ProductsRepository.IsNameExists(product.ProductName, product.productId))
                return Conflict("Product name already exists");

            bool saved = product.productId == 0
                ? uow.ProductsRepository.Create(product)
                : uow.ProductsRepository.Update(product);
            if (!saved)
                return NotFound("Product not found");
            return product.productId;
        }

        // ---------- Screen 14: categories ----------

        [HttpGet]
        public ActionResult<CategoriesManagementViewModel> Categories()
        {
            using RepositoryUOW uow = new RepositoryUOW();

            return new CategoriesManagementViewModel
            {
                Categories = uow.CategoriesRepository.GetAll(),
                Products = uow.ProductsRepository.GetAll()      // to count products in each category
            };
        }

        // Id 0 adds a new category, other id updates it. deleteId deletes a category.
        [HttpPost]
        public ActionResult<int> Categories(Categories? category = null, int deleteId = 0)
        {
            if (deleteId != 0)
                return DeleteCategory(deleteId);
            if (category == null)
                return BadRequest("Category is required");

            using RepositoryUOW uow = new RepositoryUOW();

            if (uow.CategoriesRepository.IsNameExists(category.CategoryName, category.CategoryId))
                return Conflict("Category name already exists");

            bool saved = category.CategoryId == 0
                ? uow.CategoriesRepository.Create(category)
                : uow.CategoriesRepository.Update(category);
            if (!saved)
                return NotFound("Category not found");
            return category.CategoryId;
        }

        private ActionResult DeleteCategory(int categoryId)
        {
            using RepositoryUOW uow = new RepositoryUOW();

            if (uow.CategoriesRepository.GetById(categoryId) == null)
                return NotFound("Category not found");
            if (!uow.CategoriesRepository.Delete(categoryId))
                return Conflict("Category has products and cannot be deleted");
            return Ok();
        }

        // ---------- Screen 15: orders queue (FIFO) ----------

        // Open orders, oldest first.
        [HttpGet]
        public ActionResult<OrdersManagementViewModel> Orders()
        {
            using RepositoryUOW uow = new RepositoryUOW();

            List<Orders> orders = uow.OrdersRepository.GetOpenOrdersQueue().ToList();
            return new OrdersManagementViewModel
            {
                Orders = orders,
                OrderItems = orders.SelectMany(o => uow.OrderItemsRepository.GetByOrder(o.OrderId)).ToList(),
                Products = uow.ProductsRepository.GetAll(),
                Users = uow.UsersRepository.GetCustomersWithOrders(),
                OrderStatuses = uow.OrderStatusRepository.GetAll()
            };
        }

        // Changes the order status. Cancelling also returns the items to stock.
        [HttpPost]
        public IActionResult Orders(int orderId, int orderStatusId)
        {
            using RepositoryUOW uow = new RepositoryUOW();

            Orders? order = uow.OrdersRepository.GetById(orderId);
            if (order == null)
                return NotFound("Order not found");
            if (uow.OrderStatusRepository.GetById(orderStatusId) == null)
                return BadRequest("Order status not found");
            if (order.OrderStatusId == OrdersRepository.StatusCancelled || order.OrderStatusId == OrdersRepository.StatusRefunded)
                return Conflict("Order was already cancelled or refunded");

            if (orderStatusId == OrdersRepository.StatusCancelled)
                uow.CancelOrder(orderId);
            else
                uow.OrdersRepository.UpdateStatus(orderId, orderStatusId);
            return Ok();
        }

        // ---------- Screen 16: low stock ----------

        [HttpGet]
        public ActionResult<LowStockAlertsViewModel> LowStock(int threshold = LowStockThreshold)
        {
            using RepositoryUOW uow = new RepositoryUOW();

            return new LowStockAlertsViewModel
            {
                Threshold = threshold,
                LowStockProducts = uow.ProductsRepository.GetLowStock(threshold),
                Categories = uow.CategoriesRepository.GetAll()
            };
        }

        // Adds items to stock.
        [HttpPost]
        public IActionResult LowStock(int productId, [Range(1, 10000)] int amountToAdd)
        {
            using RepositoryUOW uow = new RepositoryUOW();

            if (!uow.ProductsRepository.AddStock(productId, amountToAdd))
                return NotFound("Product not found");
            return Ok();
        }
    }
}
