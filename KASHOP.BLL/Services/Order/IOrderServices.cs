using KASHOP.DAL.Dto.Request;
using KASHOP.DAL.Dto.Response;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;

namespace KASHOP.BLL.Services.Order
{
    public interface IOrderServices
    {
        //Task<Result<List<CategoryResponse>>> GetAllOrders();
        //Task<Result<CategoryResponse>> GetCategory(Expression<Func<DAL.Models.Category, bool>> filter);
        //Task<Result<bool>> Create(CategoryRequest request);
        //Task<Result<CategoryResponse>> Update(int id, CategoryRequest request);
        //Task<Result<bool>> Delete(int id);
        Task<Result<OrderResponse>> Checkout(CheckoutRequest request);
        //Task<Result<PagedResponse<OrderSummaryResponse>>> GetMyOrders(int page, int pageSize);
        Task<Result<OrderResponse>> GetMyOrder(int orderId);
        Task<Result<bool>> CancelMyOrder(int orderId);
    }
}
