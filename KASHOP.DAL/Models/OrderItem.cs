using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KASHOP.DAL.Models
{
    public class OrderItem
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public Order Order { get; set; } = null!;
        public int ProductId { get; set; }
        public Product Product { get; set; } = null!;
       public decimal BasePrice { get; set; }
        public decimal Discount { get; set; }
        public decimal UnitPrice { get; set; }   // السعر النهائي للقطعة بعد الخصم
        public int Count { get; set; }
        public decimal TotalPrice => UnitPrice * Count;
    }
}
