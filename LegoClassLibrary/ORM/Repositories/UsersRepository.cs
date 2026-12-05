using LegoClassLibrary.Models;
using LegoClassLibrary.ORM.DataAccess;
using LegoClassLibrary.ORM.Factory;

namespace LegoClassLibrary.ORM.Repositories
{
    /// <summary>
    /// טבלת Users. מסכים: 3 הרשמה, 4 התחברות, 5 פרופיל, 10 התחברות מנהל, 15.8.
    /// הסיסמה לא נבדקת ב-SQL: שולפים את PasswordHash ומאמתים PBKDF2 ב-C#.
    /// </summary>
    public class UsersRepository : Repository, IRepository<Users>
    {
        private const string Columns = "UserId, UserName, Email, PasswordHash, FullName, Phone, Address, IsAdmin";

        public UsersRepository(IDbContext dbContext, ModelsFactory modelsFactory) : base(dbContext, modelsFactory) { }

        // ---------- CRUD ----------

        /// <summary>3.3 – הוספת לקוח חדש (PasswordHash כבר מגובב).</summary>
        public bool Create(Users model)
        {
            string sql = "INSERT INTO Users (UserName, Email, PasswordHash, FullName, Phone, Address, IsAdmin) " +
                         "VALUES (@UserName, @Email, @PasswordHash, @FullName, @Phone, @Address, @IsAdmin)";
            dbContext.AddParameter("@UserName", model.UserName);
            dbContext.AddParameter("@Email", model.Email);
            dbContext.AddParameter("@PasswordHash", model.PasswordHash);
            dbContext.AddParameter("@FullName", model.FullName);
            dbContext.AddParameter("@Phone", model.Phone);
            dbContext.AddParameter("@Address", model.Address);
            dbContext.AddParameter("@IsAdmin", model.IsAdmin);
            if (dbContext.Insert(sql) == 0)
                return false;
            model.UserId = dbContext.GetLastInsertId();
            return true;
        }

        /// <summary>5.3 – עדכון פרטים אישיים (בלי סיסמה והרשאות).</summary>
        public bool Update(Users model)
        {
            string sql = "UPDATE Users SET UserName = @UserName, Email = @Email, FullName = @FullName, Phone = @Phone " +
                         "WHERE UserId = @UserId";
            dbContext.AddParameter("@UserName", model.UserName);
            dbContext.AddParameter("@Email", model.Email);
            dbContext.AddParameter("@FullName", model.FullName);
            dbContext.AddParameter("@Phone", model.Phone);
            dbContext.AddParameter("@UserId", model.UserId);
            return dbContext.Update(sql) > 0;
        }

        /// <summary>מחיקת משתמש (רק אם אין לו הזמנות – אחרת ה-FK חוסם). קודם מרוקנים את העגלה שלו.</summary>
        public bool Delete(int id)
        {
            dbContext.AddParameter("@UserId", id);
            if (ReadInt("SELECT COUNT(*) FROM Orders WHERE UserId = @UserId") > 0)
                return false;
            dbContext.AddParameter("@UserId", id);
            dbContext.Delete("DELETE FROM CartItem WHERE UserId = @UserId");
            dbContext.AddParameter("@UserId", id);
            return dbContext.Delete("DELETE FROM Users WHERE UserId = @UserId") > 0;
        }

        /// <summary>5.1 – פרטי הפרופיל.</summary>
        public Users? GetById(int id)
        {
            dbContext.AddParameter("@UserId", id);
            return ReadSingle($"SELECT {Columns} FROM Users WHERE UserId = @UserId", modelsFactory.UsersCreator);
        }

        public List<Users> GetAll()
        {
            return ReadList($"SELECT {Columns} FROM Users ORDER BY FullName", modelsFactory.UsersCreator);
        }

        // ---------- 3. הרשמה ----------

        /// <summary>3.1 – האם האימייל כבר רשום.</summary>
        public bool IsEmailExists(string email)
        {
            dbContext.AddParameter("@Email", email);
            return ReadInt("SELECT COUNT(*) FROM Users WHERE Email = @Email") > 0;
        }

        /// <summary>3.2 – האם שם המשתמש כבר תפוס.</summary>
        public bool IsUserNameExists(string userName)
        {
            dbContext.AddParameter("@UserName", userName);
            return ReadInt("SELECT COUNT(*) FROM Users WHERE UserName = @UserName") > 0;
        }

        // ---------- 4. התחברות ----------

        /// <summary>4.1 – שליפת משתמש לפי אימייל.</summary>
        public Users? GetByEmail(string email)
        {
            dbContext.AddParameter("@Email", email);
            return ReadSingle($"SELECT {Columns} FROM Users WHERE Email = @Email", modelsFactory.UsersCreator);
        }

        // ---------- 5. פרופיל ----------

        /// <summary>5.2 – האם האימייל תפוס ע"י משתמש אחר.</summary>
        public bool IsEmailTakenByOther(string email, int userId)
        {
            dbContext.AddParameter("@Email", email);
            dbContext.AddParameter("@UserId", userId);
            return ReadInt("SELECT COUNT(*) FROM Users WHERE Email = @Email AND UserId <> @UserId") > 0;
        }

        /// <summary>5.4 – עדכון כתובת למשלוח.</summary>
        public bool UpdateShippingAddress(int userId, string address)
        {
            dbContext.AddParameter("@Address", address);
            dbContext.AddParameter("@UserId", userId);
            return dbContext.Update("UPDATE Users SET Address = @Address WHERE UserId = @UserId") > 0;
        }

        /// <summary>5.5 – שינוי סיסמה (הגיבוב החדש מחושב ב-C#).</summary>
        public bool UpdatePassword(int userId, string newPasswordHash)
        {
            dbContext.AddParameter("@PasswordHash", newPasswordHash);
            dbContext.AddParameter("@UserId", userId);
            return dbContext.Update("UPDATE Users SET PasswordHash = @PasswordHash WHERE UserId = @UserId") > 0;
        }

        // ---------- 10. התחברות מנהל ----------

        /// <summary>10.1 – שליפת מנהל לפי אימייל (לקוח רגיל יקבל null).</summary>
        public Users? GetAdminByEmail(string email)
        {
            dbContext.AddParameter("@Email", email);
            return ReadSingle($"SELECT {Columns} FROM Users WHERE Email = @Email AND IsAdmin = True", modelsFactory.UsersCreator);
        }

        // ---------- 15. תור הזמנות ----------

        /// <summary>15.8 – הלקוחות שיש להם הזמנות (לרשימת Users ב-OrdersManagementViewModel).</summary>
        public List<Users> GetCustomersWithOrders()
        {
            string sql = "SELECT DISTINCT u.UserId, u.UserName, u.Email, u.FullName, u.Phone, u.Address " +
                         "FROM Users AS u INNER JOIN Orders AS o ON u.UserId = o.UserId";
            return ReadList(sql, modelsFactory.UsersCreator);
        }
    }
}
