using System.ComponentModel.DataAnnotations;

namespace LegoClassLibrary.Attributes
{
    public class PositivePriceAttribute : ValidationAttribute
    {
        public override bool IsValid(object? value)
        {
            if (value == null)
                return true;

            if (decimal.TryParse(value.ToString(), out decimal price))
            {
                return price > 0;
            }

            return false;
        }
    }
}