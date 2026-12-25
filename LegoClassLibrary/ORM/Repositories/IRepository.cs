namespace LegoClassLibrary.ORM.Repositories
{
    /// <summary>
    /// Basic actions for a table with one key.
    /// </summary>
    public interface IRepository<T>
    {
        /// <summary>Adds a row and puts the new id in the model.</summary>
        bool Create(T model);
        bool Update(T model);
        bool Delete(int id);
        T? GetById(int id);
        List<T> GetAll();
    }
}
