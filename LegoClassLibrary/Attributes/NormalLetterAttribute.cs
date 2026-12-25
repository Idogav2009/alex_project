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
                return true; // [Required] checks empty values

            string str = value.ToString()!;

            // All letters after the first must be small
            for (int i = 1; i < str.Length; i++)
            {
                char c = str[i];
                // Check only letters, skip spaces and signs
                if (char.IsLetter(c) && !char.IsLower(c))
                {
                    return false;
                }
            }

            return true; // All letters are fine
        }
    }
}