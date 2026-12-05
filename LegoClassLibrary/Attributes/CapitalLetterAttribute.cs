using System.ComponentModel.DataAnnotations;

namespace LegoClassLibrary.Attributes
{
    public class CapitalLetterAttribute : ValidationAttribute
    {
        public override bool IsValid(object? value)
        {
            if (value == null || string.IsNullOrWhiteSpace(value.ToString()))
                return true; // אם השדה ריק, [Required] מטפל בזה

            string str = value.ToString()!;

            // בדיקה שהאות הראשונה היא אות גדולה (Capital)
            if (!char.IsUpper(str[0]))
            {
                return false;
            }



            return true;
        }
    }
}