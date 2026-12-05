using System.Data;
using System.Data.OleDb;

// Access (OleDb) עובד רק ב-Windows
[assembly: System.Runtime.Versioning.SupportedOSPlatform("windows")]

namespace LegoClassLibrary.ORM.DataAccess
{
    /// <summary>
    /// מחלקה לעבודה עם מסד הנתונים (Access דרך OleDb).
    /// מחזיקה חיבור אחד, רשימת פרמטרים לשאילתה הבאה וטרנזקציה (אם נפתחה).
    /// אחרי כל הרצה רשימת הפרמטרים מתרוקנת.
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

        // ===================== הגדרת מיקום הקובץ =====================

        /// <summary>מאפשר לקבוע ידנית את הנתיב לקובץ ה-accdb (למשל בתחילת ה-Web API או ה-WPF).</summary>
        public static void SetDatabasePath(string dbPath)
        {
            connectionString = $"Provider=Microsoft.ACE.OLEDB.12.0;Data Source={dbPath}";
        }

        /// <summary>אם לא נקבע נתיב – מחפש App_Data\ido_gav_project.accdb בתיקיית ההרצה ובתיקיות שמעליה.</summary>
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

        // ===================== חיבור =====================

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

        // ===================== פרמטרים =====================

        public void AddParameter(string name, object? value)
        {
            parameters.Add(new OleDbParameter(name, value ?? DBNull.Value));
        }

        /// <summary>יוצר פקודה עם הפרמטרים שנאספו ומרוקן את הרשימה לשאילתה הבאה.</summary>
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

        // ===================== הרצת שאילתות =====================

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

        // ===================== טרנזקציה =====================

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

        // ===================== שחרור =====================

        public void Dispose()
        {
            if (transaction != null)
                Rollback();     // טרנזקציה שלא אושרה לא נשמרת
            CloseConnection();
            connection.Dispose();
        }
    }
}
