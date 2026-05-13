using ECommerceApp.Domain.Entities;
using ECommerceApp.Domain.Enums;
using ECommerceApp.Domain.Interfaces;
using ECommerceApp.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ECommerceApp.Infrastructure.Repositories;

public class GenericRepository<T> : IRepository<T> where T : class
{
    protected readonly ECommerceDbContext _context;
    protected readonly DbSet<T> _dbSet;

    public GenericRepository(ECommerceDbContext context)
    {
        _context = context;
        _dbSet = context.Set<T>();
    }

    public async Task<T?> GetByIdAsync(int id) => await _dbSet.FindAsync(id);
    public async Task<IEnumerable<T>> GetAllAsync() => await _dbSet.ToListAsync();
    public async Task AddAsync(T entity) => await _dbSet.AddAsync(entity);
    public void Update(T entity) => _dbSet.Update(entity);
    public void Delete(T entity) => _dbSet.Remove(entity);
    public async Task<int> SaveChangesAsync() => await _context.SaveChangesAsync();
}

public class CategoryRepository : GenericRepository<Category>, ICategoryRepository
{
    public CategoryRepository(ECommerceDbContext context) : base(context) { }

    public async Task<IEnumerable<Category>> GetActiveAsync()
        => await _context.Categories.Where(c => c.IsActive).ToListAsync();

    public async Task<Category?> GetWithProductsAsync(int id)
        => await _context.Categories
            .Include(c => c.Products)
            .FirstOrDefaultAsync(c => c.Id == id);
}

public class ProductRepository : GenericRepository<Product>, IProductRepository
{
    public ProductRepository(ECommerceDbContext context) : base(context) { }

    public async Task<IEnumerable<Product>> GetByCategoryIdAsync(int categoryId)
        => await _context.Products
            .Include(p => p.Category)
            .Where(p => p.CategoryId == categoryId)
            .ToListAsync();

    public async Task<IEnumerable<Product>> GetActiveAsync()
        => await _context.Products
            .Include(p => p.Category)
            .Where(p => p.IsActive)
            .ToListAsync();

    public async Task<IEnumerable<Product>> SearchByNameAsync(string name)
        => await _context.Products
            .Include(p => p.Category)
            .Where(p => p.Name.ToLower().Contains(name.ToLower()))
            .ToListAsync();

    public async Task<Product?> GetBySkuAsync(string sku)
        => await _context.Products
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.SKU == sku);

    public async Task<Product?> GetWithDetailsAsync(int id)
        => await _context.Products
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == id);
}

public class CustomerRepository : GenericRepository<Customer>, ICustomerRepository
{
    public CustomerRepository(ECommerceDbContext context) : base(context) { }

    public async Task<Customer?> GetByEmailAsync(string email)
        => await _context.Customers
            .FirstOrDefaultAsync(c => c.Email.ToLower() == email.ToLower());

    public async Task<Customer?> GetWithOrdersAsync(int id)
        => await _context.Customers
            .Include(c => c.Orders)
            .FirstOrDefaultAsync(c => c.Id == id);
}

public class OrderRepository : GenericRepository<Order>, IOrderRepository
{
    public OrderRepository(ECommerceDbContext context) : base(context) { }

    public async Task<IEnumerable<Order>> GetByCustomerIdAsync(int customerId)
        => await _context.Orders
            .Include(o => o.Customer)
            .Include(o => o.OrderItems).ThenInclude(i => i.Product)
            .Where(o => o.CustomerId == customerId)
            .ToListAsync();

    public async Task<Order?> GetWithDetailsAsync(int id)
        => await _context.Orders
            .Include(o => o.Customer)
            .Include(o => o.OrderItems).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(o => o.Id == id);

    public async Task<IEnumerable<Order>> GetByStatusAsync(OrderStatus status)
        => await _context.Orders
            .Include(o => o.Customer)
            .Include(o => o.OrderItems).ThenInclude(i => i.Product)
            .Where(o => o.Status == status)
            .ToListAsync();
}
