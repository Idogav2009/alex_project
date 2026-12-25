using System.Data;

namespace LegoClassLibrary.ORM.Factory
{
    /// <summary>
    /// Turns a database row into a model.
    /// Each model has its own creator.
    /// </summary>
    public interface ICreator<T>
    {
        T CreateModel(IDataReader dataReader);
    }
}
