using KASHOP.DAL.Dto.Request;
using KASHOP.DAL.Dto.Response;
using KASHOP.DAL.Repository.UnitOfWork;
using Mapster;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace KASHOP.BLL.Services.Order
{
    public class OrderServices : IOrderServices
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public OrderServices(IUnitOfWork unitOfWork,IHttpContextAccessor httpContextAccessor) {
            _unitOfWork = unitOfWork;
            _httpContextAccessor = httpContextAccessor;
        }
        private string? GetCurrentUserId()
        {
            return _httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        }
        public async Task<Result<bool>> CancelMyOrder(int orderId)
        {
            var userId = GetCurrentUserId();
            if (userId == null)
            {
                return Result<bool>.FailureResult("User not authenticated.");
            }
            var order = await _unitOfWork.OrderRepository.GetOneAsync(
             o => o.Id == orderId && o.UserId == userId,
             new[] { nameof(DAL.Models.Order.Items) });
            if (order == null)
            {
                return Result<bool>.FailureResult("Order not found.");
            }
            // 3. التحقق من أهلية الأوردر للإلغاء المباشر:
            // - يجب أن تكون حالته Pending (لم يتم تأكيده أو شحنه بعد).
            // - ويجب أن يكون Unpaid (غير مدفوع)، وهذا يحمي النظام مستقبلاً عند تفعيل الدفع بالفيزا
            //   حتى لا يتم إلغاء طلب مدفوع دون إجراء عملية استرجاع للمبلغ (Refund).
            if (order.orderStatus != DAL.Enums.OrderStatus.Pending ||
                order.PaymentStatus != DAL.Enums.PaymentStatus.Unpaid)
            {
                return Result<bool>.FailureResult("Only pending and unpaid orders can be cancelled directly.");
            }
            // 4. إرجاع كميات المنتجات المحجوزة في هذا الأوردر إلى المخزون (Restock)
            foreach (var item in order.Items)
            {
                var product = await _unitOfWork.ProductRepository.GetOneAsync(p=>p.Id==item.ProductId);
                if (product != null)
                {
                    product.Quantity += item.Count; 
                    _unitOfWork.ProductRepository.UpdateAsync(product);
                }
            }
            // 5. تحديث حالة الأوردر إلى ملغى (Cancelled)
            // ملاحظة: حالة الدفع (paymentStatus) تبقى Unpaid كما هي لأن العميل لم يدفع شيئاً أصلاً.
            order.orderStatus = DAL.Enums.OrderStatus.Cancelled;
            _unitOfWork.OrderRepository.UpdateAsync(order);

            // 6. حفظ جميع التغييرات (تحديث المخزون + تحديث حالة الأوردر) كوحدة واحدة في قاعدة البيانات
            await _unitOfWork.CompleteAsync();

            return Result<bool>.SuccessResult(true, "Order cancelled successfully.");
        }

        public Task<Result<OrderResponse>> Checkout(CheckoutRequest request)
        {
            throw new NotImplementedException();
        }

        public async Task<Result<OrderResponse>> GetMyOrder(int orderId)
        {
            var userId = GetCurrentUserId();
            if (userId == null) {
                return Result<OrderResponse>.FailureResult("User not authenticated.");
            }
            var order = await _unitOfWork.OrderRepository.GetOneAsync(
                o => o.Id == orderId && o.UserId == userId,
                new[] { nameof(DAL.Models.Order.Items ) });
            if (order == null)
            {
                return Result<OrderResponse>.FailureResult("Order not found.");
            }
            return Result<OrderResponse>.SuccessResult(order.Adapt<OrderResponse>(), "Success");

        }
    }
}
