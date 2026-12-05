using System.Data;

namespace LegoClassLibrary.ORM.Factory
{
    /// <summary>
    /// פונקציות עזר לקריאת ערכים מה-DataReader: מטפלות ב-NULL ובעמודות שלא קיימות בשאילתה.
    /// </summary>
    public static class DataReaderExtensions
    {
        /// <summary>האם השאילתה החזירה עמודה בשם הזה.</summary>
        public static bool HasColumn(this IDataRecord record, string column)
        {
            for (int i = 0; i < record.FieldCount; i++)
            {
                if (string.Equals(record.GetName(i), column, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private static object? GetValueOrNull(IDataRecord record, string column)
        {
            if (!record.HasColumn(column))
                return null;
            object value = record[column];
            return value == DBNull.Value ? null : value;
        }

        public static int GetIntValue(this IDataRecord record, string column)
        {
            object? value = GetValueOrNull(record, column);
            return value == null ? 0 : Convert.ToInt32(value);
        }

        public static decimal GetDecimalValue(this IDataRecord record, string column)
        {
            object? value = GetValueOrNull(record, column);
            return value == null ? 0 : Convert.ToDecimal(value);
        }

        public static string GetStringValue(this IDataRecord record, string column)
        {
            object? value = GetValueOrNull(record, column);
            return value == null ? string.Empty : Convert.ToString(value)!.Trim();
        }

        public static bool GetBoolValue(this IDataRecord record, string column)
        {
            object? value = GetValueOrNull(record, column);
            return value != null && Convert.ToBoolean(value);
        }

        public static DateTime GetDateValue(this IDataRecord record, string column)
        {
            object? value = GetValueOrNull(record, column);
            return value == null ? DateTime.MinValue : Convert.ToDateTime(value);
        }
    }
}
