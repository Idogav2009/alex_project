using System.Data;

namespace LegoClassLibrary.ORM.DataAccess
{
    /// <summary>
    /// Actions for working with the database.
    /// The repositories use this interface, so the database can be replaced.
    /// </summary>
    public interface IDbContext : IDisposable
    {
        void OpenConnection();
        void CloseConnection();

        /// <summary>Adds a parameter to the next query. The order is important.</summary>
        void AddParameter(string name, object? value);

        /// <summary>Returns rows. Close the reader before the next query.</summary>
        IDataReader Select(string sql);

        /// <summary>Returns one value (like COUNT or SUM), or null.</summary>
        object? SelectScalar(string sql);

        int Insert(string sql);
        int Update(string sql);
        int Delete(string sql);

        /// <summary>Id of the last row that was added.</summary>
        int GetLastInsertId();

        void BeginTransaction();
        void Commit();
        void Rollback();
        bool InTransaction { get; }
    }
}
