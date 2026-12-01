using IplMerchandise.Application.Features.Cart.Commands;
using IplMerchandise.Application.Features.Cart.Queries;
using IplMerchandise.Application.Features.Customers.Commands;
using IplMerchandise.Application.Features.Customers.Commands.SetDefaultCustomerAddress;
using IplMerchandise.Application.Features.Customers.Queries;
using IplMerchandise.Application.Features.Franchises.Commands;
using IplMerchandise.Application.Features.Franchises.Queries;
using IplMerchandise.Application.Features.Inventory.Commands;
using IplMerchandise.Application.Features.Inventory.Queries;
using IplMerchandise.Application.Features.Orders.Commands;
using IplMerchandise.Application.Features.Orders.Queries;
using IplMerchandise.Application.Features.Products.Commands;
using IplMerchandise.Application.Features.Products.Queries;
using IplMerchandise.Application.Features.ShippingRates.Commands;
using IplMerchandise.Application.Features.ShippingRates.Queries;

namespace IplMerchandise.Api.Extensions;

/// <summary>
/// Provides extension methods for registering Application services.
/// </summary>
public static class ApplicationServiceExtensions
{
    /// <summary>
    /// Registers Application layer services.
    /// </summary>
    public static IServiceCollection AddApplicationServices(
        this IServiceCollection services)
    {
        services.AddScoped<CreateFranchiseCommandHandler>();
        services.AddScoped<GetFranchisesQueryHandler>();
        services.AddScoped<UpdateFranchiseCommandHandler>();
        services.AddScoped<DeactivateFranchiseCommandHandler>();

        services.AddScoped<CreateProductCommandHandler>();
        services.AddScoped<UpdateProductCommandHandler>();
        services.AddScoped<DeactivateProductCommandHandler>();
        services.AddScoped<UpdateProductPriceCommandHandler>();
        services.AddScoped<GetProductsQueryHandler>();
        services.AddScoped<GetAdminOrdersQueryHandler>();

        services.AddScoped<AdjustInventoryStockCommandHandler>();
        services.AddScoped<GetInventoryQueryHandler>();
        services.AddScoped<GetAdminInventoryPageQueryHandler>();

        // Customer
        services.AddScoped<CreateCustomerCommandHandler>();
        services.AddScoped<UpdateCustomerProfileCommandHandler>();
        services.AddScoped<AddCustomerAddressCommandHandler>();
        services.AddScoped<UpdateCustomerAddressCommandHandler>();
        services.AddScoped<SetDefaultCustomerAddressCommandHandler>();
        services.AddScoped<RemoveCustomerAddressCommandHandler>();
        services.AddScoped<GetCustomerByIdentityUserIdQueryHandler>();

        services.AddScoped<CreateCustomerCommandHandler>();
        services.AddScoped<GetCustomerByIdentityUserIdQueryHandler>();

        services.AddScoped<AddCartItemCommandHandler>();
        services.AddScoped<UpdateCartItemQuantityCommandHandler>();
        services.AddScoped<RemoveCartItemCommandHandler>();
        services.AddScoped<GetCartQueryHandler>();
        services.AddScoped<ClearCartCommandHandler>();

        services.AddScoped<CheckoutCommandHandler>();
        services.AddScoped<GetCustomerOrdersQueryHandler>();
        services.AddScoped<GetOrderByIdQueryHandler>();
        services.AddScoped<UpdateOrderStatusCommandHandler>();
        services.AddScoped<CancelOrderCommandHandler>();
        services.AddScoped<ReconcileCheckoutCommandHandler>();

        services.AddScoped<CreateShippingRateCommandHandler>();
        services.AddScoped<UpdateShippingRateCommandHandler>();
        services.AddScoped<DeactivateShippingRateCommandHandler>();
        services.AddScoped<GetShippingRateQueryHandler>();
        services.AddScoped<ListShippingRatesQueryHandler>();

        return services;
    }
}
