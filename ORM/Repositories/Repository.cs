using System.Data;
using LegoClassLibrary.ORM.DataAccess;
using LegoClassLibrary.ORM.Factory;

namespace LegoClassLibrary.ORM.Repositories
{
    /// <summary>
    /// מחלקת בסיס לכל הרפוזיטוריז: מחזיקה את ה-DbContext ואת מפעל המודלים,
    /// ופונקציות עזר שהופכות תוצאת SELECT לרשימת מודלים.
    /// </summary>
    public abstract class Repository
    {
        protected readonly IDbContext dbContext;
        protected readonly ModelsFactory modelsFactory;

        protected Repository(IDbContext dbContext, ModelsFactory modelsFactory)
        {
            this.dbContext = dbContext;
            this.modelsFactory = modelsFactory;
        }

        /// <summary>מריץ SELECT וממיר כל שורה למודל בעזרת ה-Creator.</summary>
        protected List<T> ReadList<T>(string sql, ICreator<T> creator)
        {
            List<T> list = new List<T>();
            using (IDataReader reader = dbContext.Select(sql))
            {
                while (reader.Read())
                    list.Add(creator.CreateModel(reader));
            }
            return list;
        }

        /// <summary>מריץ SELECT ומחזיר את השורה הראשונה (או null).</summary>
        protected T? ReadSingle<T>(string sql, ICreator<T> creator) where T : class
        {
            using IDataReader reader = dbContext.Select(sql);
            return reader.Read() ? creator.CreateModel(reader) : null;
        }

        protected int ReadInt(string sql)
        {
            object? value = dbContext.SelectScalar(sql);
            return value == null ? 0 : Convert.ToInt32(value);
        }

        protected decimal ReadDecimal(string sql)
        {
            object? value = dbContext.SelectScalar(sql);
            return value == null ? 0 : Convert.ToDecimal(value);
        }
    }
}
