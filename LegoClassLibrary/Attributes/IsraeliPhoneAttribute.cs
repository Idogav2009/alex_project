using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace LegoClassLibrary
{
    public class IsraeliPhoneAttribute : ValidationAttribute
    {
        public override bool IsValid(object? value)
        {
            if (value == null || string.IsNullOrWhiteSpace(value.ToString()))
                return true;

            string phone = value.ToString()!;
            return Regex.IsMatch(phone, @"^05\d{8}$");
        }
    }
}