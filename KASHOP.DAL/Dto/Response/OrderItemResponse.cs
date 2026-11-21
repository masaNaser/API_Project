namespace KASHOP.DAL.Dto.Response
{
    public class OrderItemResponse
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = null!;
        public string ProductImage { get; set; } = null!;
        public decimal BasePrice { get; set; }
        public decimal Discount { get; set; }
        public decimal UnitPrice { get; set; }
        public int Count { get; set; }
        public decimal TotalPrice => UnitPrice * Count;
    }
}
