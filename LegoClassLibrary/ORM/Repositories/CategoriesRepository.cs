using LegoClassLibrary.Models;
using LegoClassLibrary.ORM.DataAccess;
using LegoClassLibrary.ORM.Factory;

namespace LegoClassLibrary.ORM.Repositories
{
    /// <summary>
    /// Categories table. Screens: 1 catalog, 13 product editor, 14 categories.
    /// </summary>
    public class CategoriesRepository : Repository, IRepository<Categories>
    {
        private const string Columns = "CategoryId, CategoryName, Description";

        public CategoriesRepository(IDbContext dbContext, ModelsFactory modelsFactory) : base(dbContext, modelsFactory) { }

        /// <summary>14.3 - Adds a category.</summary>
        public bool Create(Categories model)
        {
            dbContext.AddParameter("@CategoryName", model.CategoryName);
            dbContext.AddParameter("@Description", model.Description);
            if (dbContext.Insert("INSERT INTO Categories (CategoryName, Description) VALUES (@CategoryName, @Description)") == 0)
                return false;
            model.CategoryId = dbContext.GetLastInsertId();
            return true;
        }

        /// <summary>14.4 - Updates a category.</summary>
        public bool Update(Categories model)
        {
            dbContext.AddParameter("@CategoryName", model.CategoryName);
            dbContext.AddParameter("@Description", model.Description);
            dbContext.AddParameter("@CategoryId", model.CategoryId);
            return dbContext.Update("UPDATE Categories SET CategoryName = @CategoryName, Description = @Description " +
                                    "WHERE CategoryId = @CategoryId") > 0;
        }

        /// <summary>14.6 - Deletes a category. Returns false if it has products.</summary>
        public bool Delete(int id)
        {
            if (CountProducts(id) > 0)
                return false;
            dbContext.AddParameter("@CategoryId", id);
            return dbContext.Delete("DELETE FROM Categories WHERE CategoryId = @CategoryId") > 0;
        }

        public Categories? GetById(int id)
        {
            dbContext.AddParameter("@CategoryId", id);
            return ReadSingle($"SELECT {Columns} FROM Categories WHERE CategoryId = @CategoryId", modelsFactory.CategoriesCreator);
        }

        /// <summary>1.2 / 13.1 / 14.1 - All categories by name.</summary>
        public List<Categories> GetAll()
        {
            return ReadList($"SELECT {Columns} FROM Categories ORDER BY CategoryName", modelsFactory.CategoriesCreator);
        }

        /// <summary>14.1 - All categories with the number of products in each.</summary>
        public List<(Categories Category, int ProductsCount)> GetAllWithProductsCount()
        {
            string sql = "SELECT c.CategoryId, c.CategoryName, c.Description, " +
                         "(SELECT COUNT(*) FROM Products AS p WHERE p.categoryId = c.CategoryId) AS ProductsCount " +
                         "FROM Categories AS c ORDER BY c.CategoryName";
            List<(Categories, int)> list = new List<(Categories, int)>();
            using (var reader = dbContext.Select(sql))
            {
                while (reader.Read())
                    list.Add((modelsFactory.CategoriesCreator.CreateModel(reader), reader.GetIntValue("ProductsCount")));
            }
            return list;
        }

        /// <summary>14.2 - Checks if another category has this name (id 0 for a new one).</summary>
        public bool IsNameExists(string categoryName, int categoryId)
        {
            dbContext.AddParameter("@CategoryName", categoryName);
            dbContext.AddParameter("@CategoryId", categoryId);
            return ReadInt("SELECT COUNT(*) FROM Categories WHERE CategoryName = @CategoryName AND CategoryId <> @CategoryId") > 0;
        }

        /// <summary>14.5 - Number of products in the category.</summary>
        public int CountProducts(int categoryId)
        {
            dbContext.AddParameter("@CategoryId", categoryId);
            return ReadInt("SELECT COUNT(*) FROM Products WHERE categoryId = @CategoryId");
        }
    }
}
