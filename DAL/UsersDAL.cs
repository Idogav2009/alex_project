using System.Data;
using LegoClassLibrary.Models;

namespace LegoClassLibrary.DAL
{
    /// <summary>
    /// שאילתות על טבלת Users.
    /// מסכים: 3 הרשמה, 4 התחברות, 5 פרופיל, 10 התחברות מנהל, 15 תור הזמנות (פרטי לקוחות).
    /// הסיסמה לא נבדקת ב-SQL: שולפים את PasswordHash ומאמתים PBKDF2 ב-C#.
    /// </summary>
    public static class UsersDAL
    {
        private const string UserColumns = "UserId, UserName, Email, PasswordHash, FullName, Phone, Address, IsAdmin";

        private static Users MapUser(IDataRecord r)
        {
            return new Users
            {
                UserId = DBHelper.GetInt(r, "UserId"),
                UserName = DBHelper.GetString(r, "UserName"),
                Email = DBHelper.GetString(r, "Email"),
                PasswordHash = DBHelper.GetString(r, "PasswordHash"),
                FullName = DBHelper.GetString(r, "FullName"),
                Phone = DBHelper.GetString(r, "Phone"),
                Address = DBHelper.GetString(r, "Address"),
                IsAdmin = DBHelper.GetBool(r, "IsAdmin")
            };
        }

        // ===================== 3. הרשמה =====================

        /// <summary>3.1 – האם האימייל כבר רשום.</summary>
        public static bool IsEmailExists(string email)
        {
            return Convert.ToInt32(DBHelper.ExecuteScalar("SELECT COUNT(*) FROM Users WHERE Email = ?", email)) > 0;
        }

        /// <summary>3.2 – האם שם המשתמש כבר תפוס.</summary>
        public static bool IsUserNameExists(string userName)
        {
            return Convert.ToInt32(DBHelper.ExecuteScalar("SELECT COUNT(*) FROM Users WHERE UserName = ?", userName)) > 0;
        }

        /// <summary>3.3 – הוספת לקוח חדש (PasswordHash כבר מגובב). מחזיר את ה-UserId החדש.</summary>
        public static int InsertUser(Users user)
        {
            string sql = "INSERT INTO Users (UserName, Email, PasswordHash, FullName, Phone, Address, IsAdmin) " +
                         "VALUES (?, ?, ?, ?, ?, ?, False)";
            return DBHelper.ExecuteInsertAndGetId(sql,
                user.UserName, user.Email, user.PasswordHash, user.FullName, user.Phone, user.Address);
        }

        // ===================== 4. התחברות =====================

        /// <summary>4.1 – שליפת משתמש לפי אימייל (null אם לא קיים).</summary>
        public static Users? GetUserByEmail(string email)
        {
            string sql = $"SELECT {UserColumns} FROM Users WHERE Email = ?";
            return DBHelper.ExecuteSingle(sql, MapUser, email);
        }

        // ===================== 5. פרופיל =====================

        /// <summary>5.1 – פרטי הפרופיל.</summary>
        public static Users? GetUserById(int userId)
        {
            string sql = $"SELECT {UserColumns} FROM Users WHERE UserId = ?";
            return DBHelper.ExecuteSingle(sql, MapUser, userId);
        }

        /// <summary>5.2 – האם האימייל תפוס ע"י משתמש אחר.</summary>
        public static bool IsEmailTakenByOther(string email, int userId)
        {
            string sql = "SELECT COUNT(*) FROM Users WHERE Email = ? AND UserId <> ?";
            return Convert.ToInt32(DBHelper.ExecuteScalar(sql, email, userId)) > 0;
        }

        /// <summary>5.3 – עדכון פרטים אישיים.</summary>
        public static bool UpdateUserDetails(Users user)
        {
            string sql = "UPDATE Users SET UserName = ?, Email = ?, FullName = ?, Phone = ? WHERE UserId = ?";
            return DBHelper.ExecuteNonQuery(sql, user.UserName, user.Email, user.FullName, user.Phone, user.UserId) > 0;
        }

        /// <summary>5.4 – עדכון כתובת למשלוח.</summary>
        public static bool UpdateShippingAddress(int userId, string address)
        {
            return DBHelper.ExecuteNonQuery("UPDATE Users SET Address = ? WHERE UserId = ?", address, userId) > 0;
        }

        /// <summary>5.5 – שינוי סיסמה (הגיבוב החדש מחושב ב-C#).</summary>
        public static bool UpdatePassword(int userId, string newPasswordHash)
        {
            return DBHelper.ExecuteNonQuery("UPDATE Users SET PasswordHash = ? WHERE UserId = ?", newPasswordHash, userId) > 0;
        }

        // ===================== 10. התחברות מנהל =====================

        /// <summary>10.1 – שליפת מנהל לפי אימייל (לקוח רגיל יקבל null).</summary>
        public static Users? GetAdminByEmail(string email)
        {
            string sql = $"SELECT {UserColumns} FROM Users WHERE Email = ? AND IsAdmin = True";
            return DBHelper.ExecuteSingle(sql, MapUser, email);
        }

        // ===================== 15. תור הזמנות =====================

        /// <summary>15.8 – הלקוחות שיש להם הזמנות (לרשימת Users ב-OrdersManagementViewModel).</summary>
        public static List<Users> GetCustomersWithOrders()
        {
            string sql = "SELECT DISTINCT u.UserId, u.UserName, u.Email, u.FullName, u.Phone, u.Address " +
                         "FROM Users AS u INNER JOIN Orders AS o ON u.UserId = o.UserId";
            return DBHelper.ExecuteList(sql, r => new Users
            {
                UserId = DBHelper.GetInt(r, "UserId"),
                UserName = DBHelper.GetString(r, "UserName"),
                Email = DBHelper.GetString(r, "Email"),
                FullName = DBHelper.GetString(r, "FullName"),
                Phone = DBHelper.GetString(r, "Phone"),
                Address = DBHelper.GetString(r, "Address")
            });
        }
    }
}
