using KASHOP.DAL.Enums;

namespace KASHOP.DAL.Dto.Response
{
    public class OrderResponse
    {
        public int Id { get; set; }
        public string? UserName { get; set; }
        public DateTime OrderDate { get; set; }
        public OrderStatus Status { get; set; }
        public PaymentMethod PaymentMethod { get; set; }
        public PaymentStatus PaymentStatus { get; set; }
        public decimal TotalAmount { get; set; }

        public string FullName { get; set; } = null!;
        public string PhoneNumber { get; set; } = null!;
        public string City { get; set; } = null!;
        public string Street { get; set; } = null!;
        public string? Notes { get; set; }

        public List<OrderItemResponse> Items { get; set; } = new();
    }
}
