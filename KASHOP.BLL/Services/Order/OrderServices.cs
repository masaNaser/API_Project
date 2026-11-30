using KASHOP.DAL.Dto.Request;
using KASHOP.DAL.Dto.Response;
using KASHOP.DAL.Models;
using KASHOP.DAL.Repository.UnitOfWork;
using Mapster;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;

namespace KASHOP.BLL.Services.Order
{
    public class OrderServices : IOrderServices
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly UserManager<ApplicationUser> _userManager;

        public OrderServices(IUnitOfWork unitOfWork,IHttpContextAccessor httpContextAccessor,UserManager<ApplicationUser> userManager) {
            _unitOfWork = unitOfWork;
            _httpContextAccessor = httpContextAccessor;
            _userManager = userManager;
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

        public async Task<Result<OrderResponse>> Checkout(CheckoutRequest request)
        {
            // 1. التحقق من هوية المستخدم وجلب بياناته
            var userId = GetCurrentUserId();
            if (string.IsNullOrWhiteSpace(userId))
            {
                return Result<OrderResponse>.FailureResult("User not authenticated.");
            }

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return Result<OrderResponse>.FailureResult("User not found.");
            }

            // 2. جلب عناصر سلة المشتريات الخاصة بالمستخدم مع بيانات المنتج
            var cartItems = await _unitOfWork.CartRepository.GetAllAsync(filter:c=>c.UserId==userId,
                includes:new string[] {nameof(CartItem.Product)});

            if (!cartItems.Any()) { 
                return Result<OrderResponse>.FailureResult("Cart is empty.");
            }

            // 3. التحقق من بيانات الشحن الأساسية
            var fullName = !string.IsNullOrWhiteSpace(request.FullName) ? request.FullName : user.UserName; // أو user.FullName حسب الموجود في ApplicationUser
            var city = !string.IsNullOrWhiteSpace(request.City) ? request.City : user.City;
            var street = !string.IsNullOrWhiteSpace(request.Address) ? request.Address : user.Address;
            var phoneNumber = !string.IsNullOrWhiteSpace(request.PhoneNumber) ? request.PhoneNumber : user.PhoneNumber;

            if (string.IsNullOrWhiteSpace(fullName) ||
                string.IsNullOrWhiteSpace(city) ||
                string.IsNullOrWhiteSpace(street) ||
                string.IsNullOrWhiteSpace(phoneNumber)
               )
            {
                return Result<OrderResponse>.FailureResult("FullName, City, Street, and PhoneNumber are required.");
            }

            // 3. التحقق من توفر المخزون وخصم الكميات قبل إنشاء الأوردر
            foreach (var cartItem in cartItems)
            {
                var product = cartItem.Product ?? await _unitOfWork.ProductRepository.GetOneAsync(c=>c.Id==cartItem.ProductId);

                if (product == null)
                {
                    return Result<OrderResponse>.FailureResult($"Product with ID {cartItem.ProductId} was not found.");
                }

                if (product.Quantity < cartItem.Count)
                {
                    return Result<OrderResponse>.FailureResult(
                        $"Insufficient stock for '{product.Id}'. Available quantity: {product.Quantity}.");
                }

                // خصم الكمية فوراً لحجزها لهذا الطلب (وسيتم إرجاعها في CancelMyOrder إذا ألغي الطلب وهو Pending)
                product.Quantity -= cartItem.Count;
                _unitOfWork.ProductRepository.UpdateAsync(product);
            }
            // 4. بناء عناصر الأوردر وحساب المبلغ الإجمالي

            var orderItems = new List<DAL.Models.OrderItem>();

            // 5. بناء عناصر الأوردر وحساب المبلغ الإجمالي
            decimal totalPrice = 0m;
            foreach (var cartItem in cartItems)
            {
                var unitPrice = cartItem.Product!.BasePrice;
                totalPrice += unitPrice * cartItem.Count;

                orderItems.Add(new DAL.Models.OrderItem
                {
                    ProductId = cartItem.ProductId,
                    Count = cartItem.Count,
                    UnitPrice = unitPrice // يُفضّل حفظ السعر وقت الشراء حتى لا يتأثر بتغير أسعار المنتجات لاحقاً
                });
            }
            // 6. إنشاء الأوردر (CashOnDelivery + Pending + Unpaid)
            var order = new DAL.Models.Order
            {
                UserId = userId,
                OrderDate = DateTime.UtcNow, 
                orderStatus = DAL.Enums.OrderStatus.Pending,
                PaymentMethod = DAL.Enums.PaymentMethod.CashOnDelivery,
                PaymentStatus = DAL.Enums.PaymentStatus.Unpaid,
                TotalAmount = totalPrice,
                FullName = fullName,
                City = city,
                Street = street,
                PhoneNumber = phoneNumber,
                Notes = request.Notes,
                Items = orderItems
            };
            await _unitOfWork.OrderRepository.CreateAsync(order);

            // 6. تفريغ سلة المشتريات الخاصة بالمستخدم
            foreach (var cartItem in cartItems)
            {
               _unitOfWork.CartRepository.DeleteAsync(cartItem);
            }

            // 8. حفظ جميع التغييرات في قاعدة البيانات
            await _unitOfWork.CompleteAsync();

            // 9. تحويل الأوردر إلى OrderResponse وإرجاع النتيجة
            var response = order.Adapt<OrderResponse>();
            return Result<OrderResponse>.SuccessResult(response, "Order placed successfully.");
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
