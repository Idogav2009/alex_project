using System.Data;
using System.Data.OleDb;

// Access (OleDb) עובד רק ב-Windows
[assembly: System.Runtime.Versioning.SupportedOSPlatform("windows")]

namespace LegoClassLibrary.DAL
{
    /// <summary>
    /// מחלקת עזר לגישה למסד הנתונים (Access).
    /// כל מחלקות ה-DAL משתמשות בה כדי להריץ שאילתות.
    /// הפרמטרים ב-OleDb נקשרים לפי הסדר שבו הם מופיעים בשאילתה, לכן יש להעביר אותם באותו סדר.
    /// </summary>
    public static class DBHelper
    {
        private const string DbFileName = "ido_gav_project.accdb";
        private static string? connectionString;

        /// <summary>מאפשר לקבוע ידנית את הנתיב לקובץ ה-accdb (למשל מה-WPF או מה-Web API).</summary>
        public static void SetDatabasePath(string dbPath)
        {
            connectionString = $"Provider=Microsoft.ACE.OLEDB.12.0;Data Source={dbPath}";
        }

        /// <summary>מחפש את App_Data\ido_gav_project.accdb בתיקיית ההרצה ובתיקיות שמעליה.</summary>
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
            throw new FileNotFoundException("Database file not found. Call DBHelper.SetDatabasePath first.", DbFileName);
        }

        public static OleDbConnection GetConnection()
        {
            return new OleDbConnection(GetConnectionString());
        }

        /// <summary>יוצר פקודה עם פרמטרים (לפי הסדר).</summary>
        public static OleDbCommand CreateCommand(string sql, OleDbConnection conn, OleDbTransaction? tran, params object?[] parameters)
        {
            OleDbCommand cmd = new OleDbCommand(sql, conn, tran);
            foreach (object? value in parameters)
            {
                cmd.Parameters.AddWithValue("?", value ?? DBNull.Value);
            }
            return cmd;
        }

        /// <summary>INSERT / UPDATE / DELETE – מחזיר את מספר השורות שהושפעו.</summary>
        public static int ExecuteNonQuery(string sql, params object?[] parameters)
        {
            using OleDbConnection conn = GetConnection();
            conn.Open();
            using OleDbCommand cmd = CreateCommand(sql, conn, null, parameters);
            return cmd.ExecuteNonQuery();
        }

        /// <summary>שאילתה שמחזירה ערך בודד (COUNT, SUM, MAX...).</summary>
        public static object? ExecuteScalar(string sql, params object?[] parameters)
        {
            using OleDbConnection conn = GetConnection();
            conn.Open();
            using OleDbCommand cmd = CreateCommand(sql, conn, null, parameters);
            object? result = cmd.ExecuteScalar();
            return result == DBNull.Value ? null : result;
        }

        /// <summary>INSERT ואחריו SELECT @@IDENTITY על אותו חיבור – מחזיר את המזהה החדש.</summary>
        public static int ExecuteInsertAndGetId(string sql, params object?[] parameters)
        {
            using OleDbConnection conn = GetConnection();
            conn.Open();
            using OleDbCommand cmd = CreateCommand(sql, conn, null, parameters);
            cmd.ExecuteNonQuery();
            using OleDbCommand idCmd = new OleDbCommand("SELECT @@IDENTITY", conn);
            return Convert.ToInt32(idCmd.ExecuteScalar());
        }

        /// <summary>SELECT שמחזיר רשימה – כל שורה מומרת לאובייקט בעזרת הפונקציה map.</summary>
        public static List<T> ExecuteList<T>(string sql, Func<IDataRecord, T> map, params object?[] parameters)
        {
            List<T> list = new List<T>();
            using OleDbConnection conn = GetConnection();
            conn.Open();
            using OleDbCommand cmd = CreateCommand(sql, conn, null, parameters);
            using OleDbDataReader reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(map(reader));
            }
            return list;
        }

        /// <summary>SELECT שמחזיר שורה אחת (או null אם לא נמצאה).</summary>
        public static T? ExecuteSingle<T>(string sql, Func<IDataRecord, T> map, params object?[] parameters) where T : class
        {
            return ExecuteList(sql, map, parameters).FirstOrDefault();
        }

        // ---------- פונקציות עזר לקריאת ערכים מהשורה (מטפלות ב-NULL) ----------

        public static int GetInt(IDataRecord r, string column)
        {
            object v = r[column];
            return v == DBNull.Value ? 0 : Convert.ToInt32(v);
        }

        public static decimal GetDecimal(IDataRecord r, string column)
        {
            object v = r[column];
            return v == DBNull.Value ? 0 : Convert.ToDecimal(v);
        }

        public static string GetString(IDataRecord r, string column)
        {
            object v = r[column];
            return v == DBNull.Value ? string.Empty : Convert.ToString(v)!;
        }

        public static bool GetBool(IDataRecord r, string column)
        {
            object v = r[column];
            return v != DBNull.Value && Convert.ToBoolean(v);
        }

        public static DateTime GetDate(IDataRecord r, string column)
        {
            object v = r[column];
            return v == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(v);
        }
    }
}
