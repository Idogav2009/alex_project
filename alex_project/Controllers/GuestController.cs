using LegoClassLibrary.Models;
using LegoClassLibrary.ORM.Repositories;
using LegoClassLibrary.Security;
using LegoClassLibrary.ViewModels.Customer;
using Microsoft.AspNetCore.Mvc;

namespace alex_project.Controllers
{
    /// <summary>
    /// Guest actions (user that is not logged in). One action for each screen, 1 to 3.
    /// Objects are changed to JSON and back automatically.
    /// A bad request gets error 400 before the action runs.
    /// </summary>
    [ApiController]
    [Route("api/[controller]/[action]")]
    public class GuestController : ControllerBase
    {
        /// <summary>Screen 1: catalog. All filters are optional.</summary>
        [HttpGet]
        public ActionResult<ProductCatalogViewModel> GetProductCatalog(
            int? categoryId, decimal? minPrice, decimal? maxPrice, string? searchText)
        {
            if (minPrice > maxPrice)
                return BadRequest("Minimum price cannot be greater than maximum price");

            using RepositoryUOW uow = new RepositoryUOW();

            // get products from the database, then filter the list
            List<Products> products;
            if (!string.IsNullOrWhiteSpace(searchText))
                products = uow.ProductsRepository.SearchByName(searchText.Trim());
            else if (categoryId != null)
                products = uow.ProductsRepository.GetByCategory(categoryId.Value);
            else
                products = uow.ProductsRepository.GetAll();

            if (categoryId != null)
                products = products.Where(p => p.categoryId == categoryId).ToList();
            if (minPrice != null)
                products = products.Where(p => p.Price >= minPrice).ToList();
            if (maxPrice != null)
                products = products.Where(p => p.Price <= maxPrice).ToList();

            return new ProductCatalogViewModel
            {
                Products = products,
                Categories = uow.CategoriesRepository.GetAll(),
                SelectedCategoryId = categoryId,
                MinPrice = minPrice,
                MaxPrice = maxPrice,
                SearchText = searchText ?? string.Empty
            };
        }

        /// <summary>Screen 2: product details and more products from the same category.</summary>
        [HttpGet]
        public ActionResult<ProductDetailsViewModel> GetProductDetails(int productId)
        {
            using RepositoryUOW uow = new RepositoryUOW();

            ProductDetailsViewModel? viewModel = uow.ProductsRepository.GetDetails(productId);
            if (viewModel == null)
                return NotFound("Product not found");

            viewModel.RelatedProducts = uow.ProductsRepository.GetRelated(viewModel.Product.categoryId, productId);
            return viewModel;
        }

        /// <summary>Screen 3: register. Returns the new user id.</summary>
        [HttpPost]
        public ActionResult<int> Register(RegisterViewModel viewModel)
        {
            using RepositoryUOW uow = new RepositoryUOW();

            if (uow.UsersRepository.IsEmailExists(viewModel.Email))
                return Conflict("Email is already registered");
            if (uow.UsersRepository.IsUserNameExists(viewModel.UserName))
                return Conflict("Username is already taken");

            Users user = new Users
            {
                UserName = viewModel.UserName,
                Email = viewModel.Email,
                PasswordHash = PasswordHasher.Hash(viewModel.Password),
                FullName = viewModel.FullName,
                Phone = viewModel.Phone,
                Address = viewModel.Address,
                IsAdmin = false     // a guest can't register as admin
            };
            uow.UsersRepository.Create(user);
            return user.UserId;
        }
    }
}
