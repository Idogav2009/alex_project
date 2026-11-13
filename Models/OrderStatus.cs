using System.ComponentModel.DataAnnotations;

namespace LegoClassLibrary.Models
{
    public class OrderStatus
    {
        public string OrderStatusId { get; set; }
        [Required(ErrorMessage = "OrderStatusName  cannot be empty")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "OrderStatusName must be between 2 and 50 characters")]
        [RegularExpression(@"^[a-zA-Z\s]+$", ErrorMessage = "OrderStatusName can only contain English letters and spaces")]
        public string OrderStatusName { get; set; }

    }
}
