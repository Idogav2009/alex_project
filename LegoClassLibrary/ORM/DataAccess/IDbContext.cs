using System.Data;

namespace LegoClassLibrary.ORM.DataAccess
{
    // Actions for working with the database.
    // The repositories use this interface, so the database can be replaced.
    public interface IDbContext : IDisposable
    {
        void OpenConnection();
        void CloseConnection();

        // Adds a parameter to the next query. The order is important.
        void AddParameter(string name, object? value);

        // Returns rows. Close the reader before the next query.
        IDataReader Select(string sql);

        // Returns one value (like COUNT or SUM), or null.
        object? SelectScalar(string sql);

        int Insert(string sql);
        int Update(string sql);
        int Delete(string sql);

        // Id of the last row that was added.
        int GetLastInsertId();

        void BeginTransaction();
        void Commit();
        void Rollback();
        bool InTransaction { get; }
    }
}
