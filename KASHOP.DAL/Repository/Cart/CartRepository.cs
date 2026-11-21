using KASHOP.DAL.Data;
using KASHOP.DAL.Repository.Generic;
using Microsoft.EntityFrameworkCore;

namespace KASHOP.DAL.Repository.Cart
{
    public class CartRepository : GenericRepository<Models.CartItem>, ICartRepository
    {
        private readonly ApplicationDbContext _context;

        public CartRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        public async Task ClearAsync(string userId)
        {
            var cartItems = await _context.CartItem
                .Where(c => c.UserId == userId)
                .ToListAsync();

            _context.CartItem.RemoveRange(cartItems);
        }
    }
}