using System.Data;
using LegoClassLibrary.Models;

namespace LegoClassLibrary.ORM.Factory
{
    public class CategoriesCreator : ICreator<Categories>
    {
        public Categories CreateModel(IDataReader dataReader)
        {
            return new Categories
            {
                CategoryId = dataReader.GetIntValue("CategoryId"),
                CategoryName = dataReader.GetStringValue("CategoryName"),
                Description = dataReader.GetStringValue("Description")
            };
        }
    }
}
