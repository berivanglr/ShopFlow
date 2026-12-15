using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using ShopFlow.Application.Abstractions.Services;
using ShopFlow.Application.Services;

namespace ShopFlow.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IInventoryService, InventoryService>();

        return services;
    }
}