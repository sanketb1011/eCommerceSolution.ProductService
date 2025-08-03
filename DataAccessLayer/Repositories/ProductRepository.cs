using DataAccessLayer.Context;
using DataAccessLayer.Entities;
using DataAccessLayer.RepositoryContracts;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace DataAccessLayer.Repositories
{
    public class ProductRepository : IProductRepository
    {
        private readonly ApplicationDbContext _context;
        public ProductRepository(ApplicationDbContext context)
        {
            _context = context;
        }
        public async Task<Product?> AddProduct(Product product)
        {
            _context.Products.Add(product);
            await _context.SaveChangesAsync();
            return product;
        }

        public async Task<bool> DeleteProduct(Guid id)
        {
            var existingProduct = _context.Products.FirstOrDefault(x => x.ProductId == id);
            if (existingProduct == null) 
            {
                return false;
            }
            _context.Products.Remove(existingProduct);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<Product?> GetProductByCondtion(Expression<Func<Product, bool>> conditionExpression)
        {
            return await _context.Products.FirstOrDefaultAsync(conditionExpression);
        }

        public async Task<Product?> GetProductById(Guid id)
        {
            return await _context.Products.FirstOrDefaultAsync(x => x.ProductId == id);
        }

        public async Task<IEnumerable<Product>> GetProducts()
        {
            return await _context.Products.ToListAsync();
        }

        public async Task<IEnumerable<Product>> GetProductsByCondition(Expression<Func<Product, bool>> conditionExpression)
        {
            return await _context.Products.Where(conditionExpression).ToListAsync();
        
        }

        public async Task<Product?> UpdateProduct(Product product)
        {
            var existingProduct = _context.Products.FirstOrDefault(x => x.ProductId == product.ProductId);

            if (existingProduct == null)
            {
                return null;
            }
            existingProduct.ProductName = product.ProductName;
            existingProduct.UnitPrice = product.UnitPrice;
            existingProduct.QuantityInStock = product.QuantityInStock;
            existingProduct.Category = product.Category;
            
            await _context.SaveChangesAsync();
            return existingProduct;
        }
    }
}
