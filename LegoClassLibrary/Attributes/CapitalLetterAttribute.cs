using System.ComponentModel.DataAnnotations;

namespace LegoClassLibrary.Attributes
{
    public class CapitalLetterAttribute : ValidationAttribute
    {
        public override bool IsValid(object? value)
        {
            if (value == null || string.IsNullOrWhiteSpace(value.ToString()))
                return true; // [Required] checks empty values

            string str = value.ToString()!;

            // The first letter must be a capital letter
            if (!char.IsUpper(str[0]))
            {
                return false;
            }



            return true;
        }
    }
}