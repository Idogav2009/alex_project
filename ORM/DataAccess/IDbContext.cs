using System.Data;

namespace LegoClassLibrary.ORM.DataAccess
{
    /// <summary>
    /// ממשק למחלקה שעובדת מול מסד הנתונים.
    /// הרפוזיטוריז עובדים מול הממשק ולא מול Access ישירות – כך אפשר להחליף מסד נתונים בלי לשנות אותם.
    /// </summary>
    public interface IDbContext : IDisposable
    {
        void OpenConnection();
        void CloseConnection();

        /// <summary>מוסיף פרמטר לשאילתה הבאה. ב-OleDb הפרמטרים נקשרים לפי הסדר שבו הם נוספו.</summary>
        void AddParameter(string name, object? value);

        /// <summary>SELECT שמחזיר שורות. חובה לסגור את ה-reader (using) לפני השאילתה הבאה.</summary>
        IDataReader Select(string sql);

        /// <summary>SELECT שמחזיר ערך בודד (COUNT, SUM, MAX...). מחזיר null אם אין ערך.</summary>
        object? SelectScalar(string sql);

        int Insert(string sql);
        int Update(string sql);
        int Delete(string sql);

        /// <summary>המזהה (AutoNumber) של השורה האחרונה שנוספה בחיבור הזה.</summary>
        int GetLastInsertId();

        void BeginTransaction();
        void Commit();
        void Rollback();
        bool InTransaction { get; }
    }
}
