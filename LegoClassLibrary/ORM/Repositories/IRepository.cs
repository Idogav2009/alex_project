namespace LegoClassLibrary.ORM.Repositories
{
    // Basic actions for a table with one key.
    public interface IRepository<T>
    {
        // Adds a row and puts the new id in the model.
        bool Create(T model);
        bool Update(T model);
        bool Delete(int id);
        T? GetById(int id);
        List<T> GetAll();
    }
}
