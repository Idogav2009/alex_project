using LegoClassLibrary.Models;

namespace LegoClassLibrary.ViewModels.Customer
{
    /// <summary>
    /// מסך אישור הזמנה (8): ההזמנה שנוצרה, הפריטים שבה, המוצרים (שם ותמונה) והסטטוס.
    /// </summary>
    public class OrderConfirmationViewModel
    {
        public Orders Order { get; set; } = new Orders();
        public List<OrderItems> OrderItems { get; set; } = new List<OrderItems>();
        public List<Products> Products { get; set; } = new List<Products>();
        public OrderStatus Status { get; set; } = new OrderStatus();
    }
}
