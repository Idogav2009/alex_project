using System.Data;

namespace LegoClassLibrary.ORM.Factory
{
    // Turns a database row into a model.
    // Each model has its own creator.
    public interface ICreator<T>
    {
        T CreateModel(IDataReader dataReader);
    }
}
