using KASHOP.DAL.Data;
using KASHOP.DAL.Repository.Cart;
using KASHOP.DAL.Repository.Category;
using KASHOP.DAL.Repository.Order;
using KASHOP.DAL.Repository.Product;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KASHOP.DAL.Repository.UnitOfWork
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly ApplicationDbContext _context;
        //طبقنا موضوع ال
        //lazy loading
        //عشان لما نحتاج ال
        //repository
        //نعمله
        //instance 
        //مرة واحدة مش كل مرة نعمل اوبجكت جديد
        private IProductRepository? _ProductRepository;
        private ICategoryRepository? _CategoryRepository;
        private ICartRepository? _CartRepository;
        private IOrderRepository? _OrderRepository;
        public IProductRepository ProductRepository { get
            {
                if (_ProductRepository == null)
                {
                    _ProductRepository = new ProductRepository(_context);
                }
                return _ProductRepository;
            } }
        public ICategoryRepository CategoryRepository { get
            {
                if (_CategoryRepository == null)
                {
                    _CategoryRepository = new CategoryRepository(_context);
                }
                return _CategoryRepository;
            } }
        public ICartRepository CartRepository
        {
            get
            {
                if (_CartRepository == null)
                {
                    _CartRepository = new CartRepository(_context);
                }
                return _CartRepository;
            }
        }
        public IOrderRepository OrderRepository
        {
            get
            {
                if (_OrderRepository == null)
                {
                    _OrderRepository = new OrderRepository(_context);
                }
                return _OrderRepository;
            }
        }
        public UnitOfWork(ApplicationDbContext context) 
        {
            _context = context;
        }


        public async ValueTask DisposeAsync()
        {
            await _context.DisposeAsync();
        }

        public async Task<int> CompleteAsync()
        {
          return await _context.SaveChangesAsync();
        }
    }
}
