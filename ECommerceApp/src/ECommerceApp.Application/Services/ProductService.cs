using ECommerceApp.Application.DTOs;
using ECommerceApp.Application.Interfaces;
using ECommerceApp.Domain.Entities;
using ECommerceApp.Domain.Interfaces;

namespace ECommerceApp.Application.Services;

public class ProductService : IProductService
{
    private readonly IProductRepository _repo;

    public ProductService(IProductRepository repo) => _repo = repo;

    public async Task<IEnumerable<ProductDto>> GetAllAsync()
        => (await _repo.GetAllAsync()).Select(MapToDto);

    public async Task<ProductDto?> GetByIdAsync(int id)
    {
        var p = await _repo.GetWithDetailsAsync(id);
        return p is null ? null : MapToDto(p);
    }

    public async Task<IEnumerable<ProductDto>> GetByCategoryAsync(int categoryId)
        => (await _repo.GetByCategoryIdAsync(categoryId)).Select(MapToDto);

    public async Task<IEnumerable<ProductDto>> GetActiveAsync()
        => (await _repo.GetActiveAsync()).Select(MapToDto);

    public async Task<IEnumerable<ProductDto>> SearchAsync(string name)
        => (await _repo.SearchByNameAsync(name)).Select(MapToDto);

    public async Task<ProductDto> CreateAsync(CreateProductDto dto)
    {
        var product = new Product
        {
            Name = dto.Name,
            Description = dto.Description,
            Price = dto.Price,
            StockQuantity = dto.StockQuantity,
            SKU = dto.SKU,
            CategoryId = dto.CategoryId
        };
        await _repo.AddAsync(product);
        await _repo.SaveChangesAsync();
        return MapToDto(product);
    }

    public async Task<ProductDto?> UpdateAsync(int id, UpdateProductDto dto)
    {
        var product = await _repo.GetByIdAsync(id);
        if (product is null) return null;

        product.Name = dto.Name;
        product.Description = dto.Description;
        product.Price = dto.Price;
        product.StockQuantity = dto.StockQuantity;
        product.IsActive = dto.IsActive;
        product.CategoryId = dto.CategoryId;
        product.UpdatedAt = DateTime.UtcNow;

        _repo.Update(product);
        await _repo.SaveChangesAsync();
        return MapToDto(product);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var product = await _repo.GetByIdAsync(id);
        if (product is null) return false;
        _repo.Delete(product);
        await _repo.SaveChangesAsync();
        return true;
    }

    private static ProductDto MapToDto(Product p) => new()
    {
        Id = p.Id,
        Name = p.Name,
        Description = p.Description,
        Price = p.Price,
        StockQuantity = p.StockQuantity,
        SKU = p.SKU,
        IsActive = p.IsActive,
        CategoryId = p.CategoryId,
        CategoryName = p.Category?.Name ?? string.Empty
    };
}
