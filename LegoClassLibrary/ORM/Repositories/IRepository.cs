namespace LegoClassLibrary.ORM.Repositories
{
    /// <summary>
    /// פעולות CRUD בסיסיות שכל רפוזיטורי של ישות עם מפתח יחיד מממש.
    /// </summary>
    public interface IRepository<T>
    {
        /// <summary>הוספה. אחרי הוספה מוצלחת המזהה החדש נכתב לתוך המודל.</summary>
        bool Create(T model);
        bool Update(T model);
        bool Delete(int id);
        T? GetById(int id);
        List<T> GetAll();
    }
}
