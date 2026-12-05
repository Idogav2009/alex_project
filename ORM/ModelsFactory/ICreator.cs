using System.Data;

namespace LegoClassLibrary.ORM.Factory
{
    /// <summary>
    /// ממשק ליוצר מודל: מקבל שורה מה-DataReader ומחזיר אובייקט מודל מלא.
    /// לכל מודל יש Creator משלו.
    /// </summary>
    public interface ICreator<T>
    {
        T CreateModel(IDataReader dataReader);
    }
}
