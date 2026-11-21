using KASHOP.DAL.Enums;
using System.ComponentModel.DataAnnotations;

namespace KASHOP.DAL.Dto.Request
{
    public class CheckoutRequest
    {
        [Required, StringLength(100)]
        public string FullName { get; set; }

        [Required, Phone, StringLength(20)]
        public string PhoneNumber { get; set; }

        [Required, StringLength(100)]
        public string City { get; set; }

        [Required, StringLength(300)]
        public string Address { get; set; }

        [StringLength(500)]
        public string? Notes { get; set; }

        [EnumDataType(typeof(PaymentMethod))]
        public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.CashOnDelivery;
    }
}
