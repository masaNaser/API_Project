using KASHOP.DAL.Dto.Request;
using KASHOP.DAL.Dto.Response;
using KASHOP.DAL.Models;
using KASHOP.DAL.Repository.UnitOfWork;
using Mapster;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace KASHOP.BLL.Services.Cart
{
    public class CartServices : ICartServices
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public CartServices(IUnitOfWork unitOfWork, IHttpContextAccessor httpContextAccessor)
        {
            _unitOfWork = unitOfWork;
            _httpContextAccessor = httpContextAccessor;
        }

        // بنجيب UserId من الـ Token مش من الـ Request عشان ما حدا يتلاعب بكارت غيره
        private string? GetCurrentUserId()
        {
            return _httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        }

        private async Task<CartItem?> GetCartItem(string userId, int productId)
        {
            return await _unitOfWork.CartRepository
                .GetOneAsync(c => c.UserId == userId && c.ProductId == productId);
        }

        public async Task<Result<List<CartItemResponse>>> GetUserCart()
        {
            var userId = GetCurrentUserId();

            if (userId is null)
            {
                return Result<List<CartItemResponse>>.FailureResult("User not authenticated");
            }

            var cartItems = await _unitOfWork.CartRepository.GetAllAsync(
                c => c.UserId == userId,
                new string[]
                {
            nameof(CartItem.Product),
            $"{nameof(CartItem.Product)}.{nameof(DAL.Models.Product.Translations)}"
                });

            var items = cartItems
                .OrderBy(c => c.CreatedDate)
                .ToList()
                .Adapt<List<CartItemResponse>>();

            return Result<List<CartItemResponse>>.SuccessResult(items, "Success");
        }
        public async Task<Result<bool>> AddToCart(CartItemRequest request)
        {
            var userId = GetCurrentUserId();
            if (userId is null)
            {
                return Result<bool>.FailureResult("User not authenticated");
            }

            if (request.Count <= 0)
            {
                return Result<bool>.FailureResult("Count must be greater than zero");
            }

            var product = await _unitOfWork.ProductRepository.GetOneAsync(p => p.Id == request.ProductId);
            if (product is null || !product.IsActive)
            {
                return Result<bool>.FailureResult("Product not found");
            }

            var existingCartItem = await GetCartItem(userId, request.ProductId);

            // نحسب الكمية الإجمالية (اللي بالكارت + المطلوبة) ونقارنها بالمخزون
            var newCount = (existingCartItem?.Count ?? 0) + request.Count;
            if (product.Quantity < newCount)
            {
                return Result<bool>.FailureResult("Not enough stock available");
            }

            if (existingCartItem is not null)
            {
                existingCartItem.Count = newCount;
            }
            else
            {
                await _unitOfWork.CartRepository.CreateAsync(new CartItem
                {
                    UserId = userId,
                    ProductId = request.ProductId,
                    Count = request.Count
                });
            }

            try
            {
                await _unitOfWork.CompleteAsync();
            }
            catch (DbUpdateException)
            {
                // الـ unique index على (UserId, ProductId): طلبين متزامنين لنفس المنتج
                return Result<bool>.FailureResult("The item was just added to your cart, please try again.");
            }

            return Result<bool>.SuccessResult(true, "Item added to cart successfully.");
        }

        public async Task<Result<bool>> IncreaseCount(int productId)
        {
            var userId = GetCurrentUserId();
            if (userId is null)
            {
                return Result<bool>.FailureResult("User not authenticated");
            }

            var cartItem = await GetCartItem(userId, productId);
            if (cartItem is null)
            {
                return Result<bool>.FailureResult("Item not found in cart");
            }

            var product = await _unitOfWork.ProductRepository.GetOneAsync(p => p.Id == productId);
            if (product is null || !product.IsActive)
            {
                return Result<bool>.FailureResult("Product is no longer available");
            }

            if (product.Quantity < cartItem.Count + 1)
            {
                return Result<bool>.FailureResult("Not enough stock available");
            }

            cartItem.Count++;
            await _unitOfWork.CompleteAsync();
            return Result<bool>.SuccessResult(true, "Item count increased successfully.");
        }

        public async Task<Result<bool>> DecreaseCount(int productId)
        {
            var userId = GetCurrentUserId();
            if (userId is null)
            {
                return Result<bool>.FailureResult("User not authenticated");
            }

            var cartItem = await GetCartItem(userId, productId);
            if (cartItem is null)
            {
                return Result<bool>.FailureResult("Item not found in cart");
            }

            if (cartItem.Count > 1)
            {
                cartItem.Count--;
                await _unitOfWork.CompleteAsync();
                return Result<bool>.SuccessResult(true, "Item count decreased successfully.");
            }

            // لو الكمية 1 وطلب ينقص، منحذف السطر
            _unitOfWork.CartRepository.DeleteAsync(cartItem);
            await _unitOfWork.CompleteAsync();
            return Result<bool>.SuccessResult(true, "Item removed from cart.");
        }

        public async Task<Result<bool>> RemoveItem(int productId)
        {
            var userId = GetCurrentUserId();
            if (userId is null)
            {
                return Result<bool>.FailureResult("User not authenticated");
            }

            var cartItem = await GetCartItem(userId, productId);
            if (cartItem is null)
            {
                return Result<bool>.FailureResult("Item not found in cart");
            }

            _unitOfWork.CartRepository.DeleteAsync(cartItem);
            await _unitOfWork.CompleteAsync();
            return Result<bool>.SuccessResult(true, "Item removed from cart.");
        }

        public async Task<Result<bool>> Clear()
        {
            var userId = GetCurrentUserId();
            if (userId is null)
            {
                return Result<bool>.FailureResult("User not authenticated");
            }

            var cartItems = await _unitOfWork.CartRepository.GetAllAsync(c => c.UserId == userId);
            if (!cartItems.Any())
            {
                // العملية idempotent: الكارت فاضي أصلاً يعني النتيجة المطلوبة متحققة
                return Result<bool>.SuccessResult(true, "Cart is already empty.");
            }

            await _unitOfWork.CartRepository.ClearAsync(userId);
            await _unitOfWork.CompleteAsync();
            return Result<bool>.SuccessResult(true, "Cart cleared successfully.");
        }
    }
}