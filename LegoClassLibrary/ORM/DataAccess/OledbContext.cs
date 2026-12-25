using System.Data;
using System.Data.OleDb;

// Access works only on Windows
[assembly: System.Runtime.Versioning.SupportedOSPlatform("windows")]

namespace LegoClassLibrary.ORM.DataAccess
{
    /// <summary>
    /// Works with the Access database.
    /// Holds one connection, the query parameters and the transaction.
    /// The parameters are cleared after each query.
    /// </summary>
    public class OledbContext : IDbContext
    {
        private const string DbFileName = "ido_gav_project.accdb";
        private static string? connectionString;

        private readonly OleDbConnection connection;
        private readonly List<OleDbParameter> parameters = new List<OleDbParameter>();
        private OleDbTransaction? transaction;

        public OledbContext()
        {
            connection = new OleDbConnection(GetConnectionString());
        }

        // ===================== File location =====================

        /// <summary>Sets the path of the database file.</summary>
        public static void SetDatabasePath(string dbPath)
        {
            connectionString = $"Provider=Microsoft.ACE.OLEDB.12.0;Data Source={dbPath}";
        }

        /// <summary>If no path was set, looks for the App_Data folder.</summary>
        private static string GetConnectionString()
        {
            if (connectionString != null)
                return connectionString;

            DirectoryInfo? dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null)
            {
                string candidate = Path.Combine(dir.FullName, "App_Data", DbFileName);
                if (File.Exists(candidate))
                {
                    SetDatabasePath(candidate);
                    return connectionString!;
                }
                dir = dir.Parent;
            }
            throw new FileNotFoundException("Database file not found. Call OledbContext.SetDatabasePath first.", DbFileName);
        }

        // ===================== Connection =====================

        public void OpenConnection()
        {
            if (connection.State != ConnectionState.Open)
                connection.Open();
        }

        public void CloseConnection()
        {
            if (connection.State != ConnectionState.Closed)
                connection.Close();
        }

        // ===================== Parameters =====================

        public void AddParameter(string name, object? value)
        {
            parameters.Add(new OleDbParameter(name, value ?? DBNull.Value));
        }

        /// <summary>Creates a command with the parameters and clears the list.</summary>
        private OleDbCommand CreateCommand(string sql)
        {
            OpenConnection();
            OleDbCommand command = new OleDbCommand(sql, connection, transaction);
            command.Parameters.AddRange(parameters.ToArray());
            parameters.Clear();
            return command;
        }

        private int ExecuteNonQuery(string sql)
        {
            using OleDbCommand command = CreateCommand(sql);
            return command.ExecuteNonQuery();
        }

        // ===================== Queries =====================

        public IDataReader Select(string sql)
        {
            OleDbCommand command = CreateCommand(sql);
            return command.ExecuteReader();
        }

        public object? SelectScalar(string sql)
        {
            using OleDbCommand command = CreateCommand(sql);
            object? result = command.ExecuteScalar();
            return result == DBNull.Value ? null : result;
        }

        public int Insert(string sql) => ExecuteNonQuery(sql);

        public int Update(string sql) => ExecuteNonQuery(sql);

        public int Delete(string sql) => ExecuteNonQuery(sql);

        public int GetLastInsertId()
        {
            return Convert.ToInt32(SelectScalar("SELECT @@IDENTITY"));
        }

        // ===================== Transaction =====================

        public bool InTransaction => transaction != null;

        public void BeginTransaction()
        {
            OpenConnection();
            transaction = connection.BeginTransaction();
        }

        public void Commit()
        {
            transaction?.Commit();
            transaction = null;
        }

        public void Rollback()
        {
            transaction?.Rollback();
            transaction = null;
        }

        // ===================== Close =====================

        public void Dispose()
        {
            if (transaction != null)
                Rollback();     // cancel what was not saved
            CloseConnection();
            connection.Dispose();
        }
    }
}
