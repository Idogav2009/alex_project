using LegoClassLibrary.Models;
using LegoClassLibrary.ORM.DataAccess;
using LegoClassLibrary.ORM.Factory;

namespace LegoClassLibrary.ORM.Repositories
{
    // Users table. Screens: 3 register, 4 login, 5 profile, 10 admin login, 15 orders.
    // The password is checked in C#, not in SQL.
    public class UsersRepository : Repository, IRepository<Users>
    {
        private const string Columns = "UserId, UserName, Email, PasswordHash, FullName, Phone, Address, IsAdmin";

        public UsersRepository(IDbContext dbContext, ModelsFactory modelsFactory) : base(dbContext, modelsFactory) { }

        // ---------- CRUD ----------

        // 3.3 - Adds a user. The password is already hashed.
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

        // 5.3 - Updates user details, without the password.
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

        // Deletes a user and the cart. Returns false if the user has orders.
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

        // 5.1 - User by id.
        public Users? GetById(int id)
        {
            dbContext.AddParameter("@UserId", id);
            return ReadSingle($"SELECT {Columns} FROM Users WHERE UserId = @UserId", modelsFactory.UsersCreator);
        }

        public List<Users> GetAll()
        {
            return ReadList($"SELECT {Columns} FROM Users ORDER BY FullName", modelsFactory.UsersCreator);
        }

        // ---------- 3. Register ----------

        // 3.1 - Checks if the email is taken.
        public bool IsEmailExists(string email)
        {
            dbContext.AddParameter("@Email", email);
            return ReadInt("SELECT COUNT(*) FROM Users WHERE Email = @Email") > 0;
        }

        // 3.2 - Checks if the username is taken.
        public bool IsUserNameExists(string userName)
        {
            dbContext.AddParameter("@UserName", userName);
            return ReadInt("SELECT COUNT(*) FROM Users WHERE UserName = @UserName") > 0;
        }

        // ---------- 4. Login ----------

        // 4.1 - User by email.
        public Users? GetByEmail(string email)
        {
            dbContext.AddParameter("@Email", email);
            return ReadSingle($"SELECT {Columns} FROM Users WHERE Email = @Email", modelsFactory.UsersCreator);
        }

        // ---------- 5. Profile ----------

        // 5.2 - Checks if another user has this email.
        public bool IsEmailTakenByOther(string email, int userId)
        {
            dbContext.AddParameter("@Email", email);
            dbContext.AddParameter("@UserId", userId);
            return ReadInt("SELECT COUNT(*) FROM Users WHERE Email = @Email AND UserId <> @UserId") > 0;
        }

        // 5.4 - Changes the address.
        public bool UpdateShippingAddress(int userId, string address)
        {
            dbContext.AddParameter("@Address", address);
            dbContext.AddParameter("@UserId", userId);
            return dbContext.Update("UPDATE Users SET Address = @Address WHERE UserId = @UserId") > 0;
        }

        // 5.5 - Changes the password hash.
        public bool UpdatePassword(int userId, string newPasswordHash)
        {
            dbContext.AddParameter("@PasswordHash", newPasswordHash);
            dbContext.AddParameter("@UserId", userId);
            return dbContext.Update("UPDATE Users SET PasswordHash = @PasswordHash WHERE UserId = @UserId") > 0;
        }

        // ---------- 10. Admin login ----------

        // 10.1 - Admin by email. Returns null for a regular customer.
        public Users? GetAdminByEmail(string email)
        {
            dbContext.AddParameter("@Email", email);
            return ReadSingle($"SELECT {Columns} FROM Users WHERE Email = @Email AND IsAdmin = True", modelsFactory.UsersCreator);
        }

        // ---------- 15. Orders queue ----------

        // 15.8 - Customers that have orders.
        public List<Users> GetCustomersWithOrders()
        {
            string sql = "SELECT DISTINCT u.UserId, u.UserName, u.Email, u.FullName, u.Phone, u.Address " +
                         "FROM Users AS u INNER JOIN Orders AS o ON u.UserId = o.UserId";
            return ReadList(sql, modelsFactory.UsersCreator);
        }
    }
}
