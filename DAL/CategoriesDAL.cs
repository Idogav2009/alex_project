using System.Data;
using LegoClassLibrary.Models;

namespace LegoClassLibrary.DAL
{
    /// <summary>
    /// שאילתות על טבלת Categories.
    /// מסכים: 1 קטלוג (תפריט סינון), 13 עורך מוצר (רשימה נפתחת), 14 ניהול קטגוריות.
    /// </summary>
    public static class CategoriesDAL
    {
        private static Categories MapCategory(IDataRecord r)
        {
            return new Categories
            {
                CategoryId = DBHelper.GetInt(r, "CategoryId"),
                CategoryName = DBHelper.GetString(r, "CategoryName"),
                Description = DBHelper.GetString(r, "Description")
            };
        }

        /// <summary>1.2 / 13.1 / 14.1 – כל הקטגוריות לפי שם.</summary>
        public static List<Categories> GetAllCategories()
        {
            string sql = "SELECT CategoryId, CategoryName, Description FROM Categories ORDER BY CategoryName";
            return DBHelper.ExecuteList(sql, MapCategory);
        }

        /// <summary>14.1 – כל הקטגוריות + מספר המוצרים בכל אחת (תת-שאילתה).</summary>
        public static List<(Categories Category, int ProductsCount)> GetCategoriesWithCount()
        {
            string sql = "SELECT c.CategoryId, c.CategoryName, c.Description, " +
                         "(SELECT COUNT(*) FROM Products AS p WHERE p.categoryId = c.CategoryId) AS ProductsCount " +
                         "FROM Categories AS c ORDER BY c.CategoryName";
            return DBHelper.ExecuteList(sql, r => (MapCategory(r), DBHelper.GetInt(r, "ProductsCount")));
        }

        /// <summary>14.2 – האם קיימת קטגוריה אחרת עם אותו שם (בהוספה מעבירים categoryId = 0).</summary>
        public static bool IsCategoryNameExists(string categoryName, int categoryId)
        {
            string sql = "SELECT COUNT(*) FROM Categories WHERE CategoryName = ? AND CategoryId <> ?";
            return Convert.ToInt32(DBHelper.ExecuteScalar(sql, categoryName, categoryId)) > 0;
        }

        /// <summary>14.3 – הוספת קטגוריה. מחזיר את ה-CategoryId החדש.</summary>
        public static int InsertCategory(Categories category)
        {
            string sql = "INSERT INTO Categories (CategoryName, Description) VALUES (?, ?)";
            return DBHelper.ExecuteInsertAndGetId(sql, category.CategoryName, category.Description);
        }

        /// <summary>14.4 – עדכון פרטי קטגוריה.</summary>
        public static bool UpdateCategory(Categories category)
        {
            string sql = "UPDATE Categories SET CategoryName = ?, Description = ? WHERE CategoryId = ?";
            return DBHelper.ExecuteNonQuery(sql, category.CategoryName, category.Description, category.CategoryId) > 0;
        }

        /// <summary>14.5 – מספר המוצרים בקטגוריה (לפני מחיקה).</summary>
        public static int CountProductsInCategory(int categoryId)
        {
            return Convert.ToInt32(DBHelper.ExecuteScalar("SELECT COUNT(*) FROM Products WHERE categoryId = ?", categoryId));
        }

        /// <summary>14.6 – מחיקת קטגוריה. מחזיר false אם יש בה מוצרים (ה-FK במסד גם חוסם את זה).</summary>
        public static bool DeleteCategory(int categoryId)
        {
            if (CountProductsInCategory(categoryId) > 0)
                return false;

            return DBHelper.ExecuteNonQuery("DELETE FROM Categories WHERE CategoryId = ?", categoryId) > 0;
        }
    }
}
