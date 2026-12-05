using System.Data;
using LegoClassLibrary.Models;

namespace LegoClassLibrary.ORM.Factory
{
    public class UsersCreator : ICreator<Users>
    {
        public Users CreateModel(IDataReader dataReader)
        {
            return new Users
            {
                UserId = dataReader.GetIntValue("UserId"),
                UserName = dataReader.GetStringValue("UserName"),
                Email = dataReader.GetStringValue("Email"),
                PasswordHash = dataReader.GetStringValue("PasswordHash"),
                FullName = dataReader.GetStringValue("FullName"),
                Phone = dataReader.GetStringValue("Phone"),
                Address = dataReader.GetStringValue("Address"),
                IsAdmin = dataReader.GetBoolValue("IsAdmin")
            };
        }
    }
}
