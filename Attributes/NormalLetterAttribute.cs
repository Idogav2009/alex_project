using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LegoClassLibrary.Attributes
{
    public class NormalLetterAttribute : ValidationAttribute
    {
        public override bool IsValid(object? value)
        {
            if (value == null || string.IsNullOrWhiteSpace(value.ToString()))
                return true; // אם השדה ריק, [Required] מטפל בזה

            string str = value.ToString()!;

            // בדיקה שכל התווים (אותיות) הם באותיות קטנות בלבד
            for (int i = 1; i < str.Length; i++)
            {
                char c = str[i];
                // אם זו אות (לא רווח או סימן), נוודא שהיא קטנה
                if (char.IsLetter(c) && !char.IsLower(c))
                {
                    return false;
                }
            }

            return true; // חובה להחזיר true בסוף אם כל התווים תקינים
        }
    }
}