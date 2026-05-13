using ECommerceApp.Application.Interfaces;
using ECommerceApp.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace ECommerceApp.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<ICustomerService, CustomerService>();
        services.AddScoped<IOrderService, OrderService>();
        return services;
    }
}
