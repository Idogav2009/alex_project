using System.Security.Claims;
using LegoClassLibrary;
using LegoClassLibrary.Models;
using LegoClassLibrary.ORM.Repositories;
using LegoClassLibrary.Security;
using LegoClassLibrary.ViewModels.Customer;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace alex_project.Controllers
{
    // Registered customer actions. One address for each screen, 4 to 9.
    // GET returns the screen data. POST sends changes.
    // The user id comes from the login cookie, not from the request.
    [ApiController]
    [Route("api/[controller]/[action]")]
    [Authorize(Roles = "Registered")]
    public class RegisteredController : ControllerBase
    {
        // Id of the logged in user.
        private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // ---------- Screen 4: login ----------

        // Login. Returns the user id. With logout=true it logs out.
        [HttpPost]
        [AllowAnonymous]
        public async Task<ActionResult<int>> Login(LoginViewModel? viewModel = null, bool logout = false)
        {
            if (logout)
            {
                await HttpContext.SignOutAsync();
                return Ok();
            }
            if (viewModel == null)
                return BadRequest("Email and password are required");

            using RepositoryUOW uow = new RepositoryUOW();

            Users? user = uow.UsersRepository.GetByEmail(viewModel.Email);
            if (user == null || !PasswordHasher.Verify(viewModel.Password, user.PasswordHash))
                return Unauthorized("Wrong email or password");

            ClaimsIdentity identity = new ClaimsIdentity(CookieAuthenticationDefaults.AuthenticationScheme);
            identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()));
            identity.AddClaim(new Claim(ClaimTypes.Role, "Registered"));
            await HttpContext.SignInAsync(new ClaimsPrincipal(identity));
            return user.UserId;
        }

        // ---------- Screen 5: profile ----------

        [HttpGet]
        public ActionResult<ProfileViewModel> Profile()
        {
            using RepositoryUOW uow = new RepositoryUOW();

            Users? user = uow.UsersRepository.GetById(CurrentUserId);
            if (user == null)
                return NotFound("User not found");

            return new ProfileViewModel
            {
                User = user,
                OrdersCount = uow.OrdersRepository.GetByUser(CurrentUserId).Count
            };
        }

        // Saves user details, and the password if a new one was sent.
        [HttpPost]
        public IActionResult Profile(ProfileViewModel viewModel)
        {
            Users user = viewModel.User;
            if (user == null)
                return BadRequest("User details are required");
            user.UserId = CurrentUserId;

            using RepositoryUOW uow = new RepositoryUOW();

            Users? current = uow.UsersRepository.GetById(user.UserId);
            if (current == null)
                return NotFound("User not found");
            if (uow.UsersRepository.IsEmailTakenByOther(user.Email, user.UserId))
                return Conflict("Email is already registered");
            bool nameChanged = !string.Equals(current.UserName, user.UserName, StringComparison.OrdinalIgnoreCase);
            if (nameChanged && uow.UsersRepository.IsUserNameExists(user.UserName))
                return Conflict("Username is already taken");

            uow.BeginTransaction();     // save everything or nothing
            uow.UsersRepository.Update(user);
            uow.UsersRepository.UpdateShippingAddress(user.UserId, user.Address);
            if (!string.IsNullOrEmpty(viewModel.NewPassword))
                uow.UsersRepository.UpdatePassword(user.UserId, PasswordHasher.Hash(viewModel.NewPassword));
            uow.Commit();
            return Ok();
        }

        // ---------- Screen 6: cart ----------

        [HttpGet]
        public ActionResult<CartViewModel> Cart()
        {
            using RepositoryUOW uow = new RepositoryUOW();

            List<CartItem> items = uow.CartItemsRepository.GetByUser(CurrentUserId);
            return new CartViewModel
            {
                CartItems = items,
                Products = items.Select(i => i.Product!).ToList(),
                TotalAmount = uow.CartItemsRepository.GetTotal(CurrentUserId)
            };
        }

        // CartItemId 0 adds a product, other id changes its quantity. deleteId removes a product.
        [HttpPost]
        public IActionResult Cart(CartItem? item = null, int deleteId = 0)
        {
            if (deleteId != 0)
                return RemoveFromCart(deleteId);
            if (item == null)
                return BadRequest("Product is required");
            if (item.CartItemId != 0)
                return UpdateCart(item);

            using RepositoryUOW uow = new RepositoryUOW();

            if (uow.ProductsRepository.GetById(item.ProductId) == null)
                return NotFound("Product not found");
            if (!uow.AddToCart(CurrentUserId, item.ProductId, item.Quantity))
                return Conflict("Not enough stock");
            return Ok();
        }

        // Changes the quantity of a product in the cart.
        private IActionResult UpdateCart(CartItem item)
        {
            using RepositoryUOW uow = new RepositoryUOW();

            CartItem? existing = uow.CartItemsRepository.GetByProduct(CurrentUserId, item.ProductId);
            if (existing == null || existing.CartItemId != item.CartItemId)
                return NotFound("Product is not in the cart");
            if (uow.ProductsRepository.GetStock(item.ProductId) < item.Quantity)
                return Conflict("Not enough stock");

            existing.Quantity = item.Quantity;
            uow.CartItemsRepository.Update(existing);
            return Ok();
        }

        // Removes a product from the cart.
        private IActionResult RemoveFromCart(int cartItemId)
        {
            using RepositoryUOW uow = new RepositoryUOW();

            if (!uow.CartItemsRepository.RemoveFromCart(cartItemId, CurrentUserId))
                return NotFound("Product is not in the cart");
            return Ok();
        }

        // ---------- Screen 7: checkout ----------

        [HttpGet]
        public ActionResult<CheckoutViewModel> Checkout()
        {
            using RepositoryUOW uow = new RepositoryUOW();

            Users? user = uow.UsersRepository.GetById(CurrentUserId);
            if (user == null)
                return NotFound("User not found");

            List<CartItem> items = uow.CartItemsRepository.GetByUser(CurrentUserId);
            return new CheckoutViewModel
            {
                User = user,
                CartItems = items,
                Products = items.Select(i => i.Product!).ToList(),
                Order = new Orders { UserId = user.UserId, TotalAmount = uow.CartItemsRepository.GetTotal(CurrentUserId) },
                OrderItems = new List<OrderItems>(),
                ShippingAddress = user.Address
            };
        }

        // Places the order. The card is not saved. Returns the order id.
        [HttpPost]
        public ActionResult<int> Checkout(CheckoutViewModel viewModel)
        {
            using RepositoryUOW uow = new RepositoryUOW();

            int orderId = uow.PlaceOrder(CurrentUserId, viewModel.ShippingAddress, out string errorMessage);
            if (orderId == 0)
                return Conflict(errorMessage);
            return orderId;
        }

        // ---------- Screen 8: order confirmation ----------

        [HttpGet]
        public ActionResult<OrderConfirmationViewModel> OrderConfirmation(int orderId)
        {
            using RepositoryUOW uow = new RepositoryUOW();

            Orders? order = uow.OrdersRepository.GetByIdForUser(orderId, CurrentUserId);
            if (order == null)
                return NotFound("Order not found");

            List<OrderItems> items = uow.OrderItemsRepository.GetByOrderForUser(orderId, CurrentUserId);
            return new OrderConfirmationViewModel
            {
                Order = order,
                OrderItems = items,
                Products = uow.ProductsRepository.GetInUserOrders(CurrentUserId)
                              .Where(p => items.Any(i => i.ProductId == p.productId)).ToList(),
                Status = uow.OrderStatusRepository.GetById(order.OrderStatusId) ?? new OrderStatus()
            };
        }

        // ---------- Screen 9: order history ----------

        [HttpGet]
        public ActionResult<OrderHistoryViewModel> OrderHistory()
        {
            using RepositoryUOW uow = new RepositoryUOW();

            return new OrderHistoryViewModel
            {
                Orders = uow.OrdersRepository.GetByUser(CurrentUserId),
                OrderItems = uow.OrderItemsRepository.GetByUser(CurrentUserId),
                Products = uow.ProductsRepository.GetInUserOrders(CurrentUserId),
                OrderStatuses = uow.OrderStatusRepository.GetAll()
            };
        }
    }
}
