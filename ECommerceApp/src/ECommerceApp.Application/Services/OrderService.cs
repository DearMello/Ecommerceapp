using ECommerceApp.Application.DTOs;
using ECommerceApp.Application.Interfaces;
using ECommerceApp.Domain.Entities;
using ECommerceApp.Domain.Enums;
using ECommerceApp.Domain.Interfaces;

namespace ECommerceApp.Application.Services;

public class OrderService : IOrderService
{
    private readonly IOrderRepository _orderRepo;
    private readonly IProductRepository _productRepo;

    public OrderService(IOrderRepository orderRepo, IProductRepository productRepo)
    {
        _orderRepo = orderRepo;
        _productRepo = productRepo;
    }

    public async Task<IEnumerable<OrderDto>> GetAllAsync()
        => (await _orderRepo.GetAllAsync()).Select(MapToDto);

    public async Task<OrderDto?> GetByIdAsync(int id)
    {
        var order = await _orderRepo.GetWithDetailsAsync(id);
        return order is null ? null : MapToDto(order);
    }

    public async Task<IEnumerable<OrderDto>> GetByCustomerIdAsync(int customerId)
        => (await _orderRepo.GetByCustomerIdAsync(customerId)).Select(MapToDto);

    public async Task<IEnumerable<OrderDto>> GetByStatusAsync(OrderStatus status)
        => (await _orderRepo.GetByStatusAsync(status)).Select(MapToDto);

    public async Task<OrderDto> CreateAsync(CreateOrderDto dto)
    {
        if (!dto.Items.Any())
            throw new InvalidOperationException("Order must contain at least one item.");

        var orderItems = new List<OrderItem>();
        decimal totalAmount = 0;

        foreach (var item in dto.Items)
        {
            var product = await _productRepo.GetByIdAsync(item.ProductId)
                ?? throw new InvalidOperationException($"Product with id {item.ProductId} not found.");

            if (!product.IsActive)
                throw new InvalidOperationException($"Product '{product.Name}' is not available.");

            if (product.StockQuantity < item.Quantity)
                throw new InvalidOperationException($"Insufficient stock for product '{product.Name}'. Available: {product.StockQuantity}, Requested: {item.Quantity}.");

            product.StockQuantity -= item.Quantity;
            product.UpdatedAt = DateTime.UtcNow;
            _productRepo.Update(product);

            var orderItem = new OrderItem
            {
                ProductId = item.ProductId,
                Quantity = item.Quantity,
                UnitPrice = product.Price
            };

            orderItems.Add(orderItem);
            totalAmount += orderItem.Quantity * orderItem.UnitPrice;
        }

        var order = new Order
        {
            CustomerId = dto.CustomerId,
            ShippingAddress = dto.ShippingAddress,
            Notes = dto.Notes,
            OrderDate = DateTime.UtcNow,
            TotalAmount = totalAmount,
            Status = OrderStatus.Pending,
            OrderItems = orderItems
        };

        await _orderRepo.AddAsync(order);
        await _orderRepo.SaveChangesAsync();
        return MapToDto(order);
    }

    public async Task<OrderDto?> UpdateStatusAsync(int id, UpdateOrderStatusDto dto)
    {
        var order = await _orderRepo.GetByIdAsync(id);
        if (order is null) return null;

        order.Status = dto.Status;
        order.UpdatedAt = DateTime.UtcNow;
        _orderRepo.Update(order);
        await _orderRepo.SaveChangesAsync();

        var detailed = await _orderRepo.GetWithDetailsAsync(id);
        return detailed is null ? null : MapToDto(detailed);
    }

    public async Task<bool> CancelAsync(int id)
    {
        var order = await _orderRepo.GetWithDetailsAsync(id);
        if (order is null) return false;

        if (order.Status == OrderStatus.Shipped || order.Status == OrderStatus.Delivered)
            throw new InvalidOperationException("Cannot cancel an order that has already been shipped or delivered.");

        foreach (var item in order.OrderItems)
        {
            var product = await _productRepo.GetByIdAsync(item.ProductId);
            if (product is not null)
            {
                product.StockQuantity += item.Quantity;
                product.UpdatedAt = DateTime.UtcNow;
                _productRepo.Update(product);
            }
        }

        order.Status = OrderStatus.Cancelled;
        order.UpdatedAt = DateTime.UtcNow;
        _orderRepo.Update(order);
        await _orderRepo.SaveChangesAsync();
        return true;
    }

    private static OrderDto MapToDto(Order o) => new()
    {
        Id = o.Id,
        CustomerId = o.CustomerId,
        CustomerFullName = o.Customer is not null ? $"{o.Customer.FirstName} {o.Customer.LastName}" : string.Empty,
        OrderDate = o.OrderDate,
        TotalAmount = o.TotalAmount,
        Status = o.Status,
        ShippingAddress = o.ShippingAddress,
        Notes = o.Notes,
        Items = o.OrderItems?.Select(i => new OrderItemDto
        {
            Id = i.Id,
            ProductId = i.ProductId,
            ProductName = i.Product?.Name ?? string.Empty,
            ProductSKU = i.Product?.SKU ?? string.Empty,
            Quantity = i.Quantity,
            UnitPrice = i.UnitPrice,
            TotalPrice = i.Quantity * i.UnitPrice
        }).ToList() ?? new()
    };
}
