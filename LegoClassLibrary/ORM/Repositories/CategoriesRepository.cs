using LegoClassLibrary.Models;
using LegoClassLibrary.ORM.DataAccess;
using LegoClassLibrary.ORM.Factory;

namespace LegoClassLibrary.ORM.Repositories
{
    /// <summary>
    /// טבלת Categories. מסכים: 1.2 תפריט סינון, 13.1 רשימה נפתחת, 14 ניהול קטגוריות.
    /// </summary>
    public class CategoriesRepository : Repository, IRepository<Categories>
    {
        private const string Columns = "CategoryId, CategoryName, Description";

        public CategoriesRepository(IDbContext dbContext, ModelsFactory modelsFactory) : base(dbContext, modelsFactory) { }

        /// <summary>14.3 – הוספת קטגוריה.</summary>
        public bool Create(Categories model)
        {
            dbContext.AddParameter("@CategoryName", model.CategoryName);
            dbContext.AddParameter("@Description", model.Description);
            if (dbContext.Insert("INSERT INTO Categories (CategoryName, Description) VALUES (@CategoryName, @Description)") == 0)
                return false;
            model.CategoryId = dbContext.GetLastInsertId();
            return true;
        }

        /// <summary>14.4 – עדכון פרטי קטגוריה.</summary>
        public bool Update(Categories model)
        {
            dbContext.AddParameter("@CategoryName", model.CategoryName);
            dbContext.AddParameter("@Description", model.Description);
            dbContext.AddParameter("@CategoryId", model.CategoryId);
            return dbContext.Update("UPDATE Categories SET CategoryName = @CategoryName, Description = @Description " +
                                    "WHERE CategoryId = @CategoryId") > 0;
        }

        /// <summary>14.6 – מחיקת קטגוריה. מחזיר false אם יש בה מוצרים (14.5).</summary>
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

        /// <summary>1.2 / 13.1 / 14.1 – כל הקטגוריות לפי שם.</summary>
        public List<Categories> GetAll()
        {
            return ReadList($"SELECT {Columns} FROM Categories ORDER BY CategoryName", modelsFactory.CategoriesCreator);
        }

        /// <summary>14.1 – כל הקטגוריות + מספר המוצרים בכל אחת (תת-שאילתה).</summary>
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

        /// <summary>14.2 – האם קיימת קטגוריה אחרת עם אותו שם (בהוספה מעבירים categoryId = 0).</summary>
        public bool IsNameExists(string categoryName, int categoryId)
        {
            dbContext.AddParameter("@CategoryName", categoryName);
            dbContext.AddParameter("@CategoryId", categoryId);
            return ReadInt("SELECT COUNT(*) FROM Categories WHERE CategoryName = @CategoryName AND CategoryId <> @CategoryId") > 0;
        }

        /// <summary>14.5 – מספר המוצרים בקטגוריה.</summary>
        public int CountProducts(int categoryId)
        {
            dbContext.AddParameter("@CategoryId", categoryId);
            return ReadInt("SELECT COUNT(*) FROM Products WHERE categoryId = @CategoryId");
        }
    }
}
