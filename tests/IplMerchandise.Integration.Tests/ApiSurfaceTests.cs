using IplMerchandise.Api.Contracts.Inventory;
using IplMerchandise.Api.Contracts.Orders;
using IplMerchandise.Api.Contracts.Products;
using IplMerchandise.Api.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace IplMerchandise.Integration.Tests;

public sealed class ApiSurfaceTests
{
    [Fact]
    public void OrdersController_Should_RequireAuthorizationAndUseOrdersRoute()
    {
        var controller = typeof(OrdersController);

        var routes = controller.GetCustomAttributes(typeof(RouteAttribute), true)
            .Cast<RouteAttribute>()
            .Select(attribute => attribute.Template)
            .ToArray();
        Assert.Contains("api/orders", routes);
        Assert.Contains("api/v1/orders", routes);
        Assert.Contains(controller.GetCustomAttributes(typeof(AuthorizeAttribute), true)
            .Cast<AuthorizeAttribute>(), attribute => attribute.Roles is null);
    }

    [Fact]
    public void ProductsController_Should_MapVersionedAndLegacyListingRoutes()
    {
        var controller = typeof(ProductsController);
        var routes = controller.GetCustomAttributes(typeof(RouteAttribute), true)
            .Cast<RouteAttribute>()
            .Select(attribute => attribute.Template)
            .ToArray();
        var listingAction = controller.GetMethod("GetByFranchise")!;

        Assert.Contains("api/products", routes);
        Assert.Contains("api/v1/products", routes);
        Assert.Contains(listingAction.GetCustomAttributes(typeof(HttpGetAttribute), true)
            .Cast<HttpGetAttribute>(), attribute => attribute.Template is null);
        Assert.Contains(listingAction.GetCustomAttributes(typeof(ProducesResponseTypeAttribute), true)
            .Cast<ProducesResponseTypeAttribute>(), attribute => attribute.Type == typeof(ProductListingResponse));
    }

    [Fact]
    public void OrderFulfilmentController_Should_RequireAdminRole()
    {
        var controller = typeof(OrderFulfilmentController);
        var authorize = Assert.Single(controller.GetCustomAttributes(typeof(AuthorizeAttribute), true)
            .Cast<AuthorizeAttribute>());

        Assert.Equal("Admin", authorize.Roles);
    }

    [Fact]
    public void AdminOrderListing_Should_RequireAdminRole()
    {
        var method = typeof(OrderFulfilmentController).GetMethod("GetAllForAdmin")!;
        var authorize = Assert.Single(method.DeclaringType!
            .GetCustomAttributes(typeof(AuthorizeAttribute), true)
            .Cast<AuthorizeAttribute>());

        Assert.Equal("Admin", authorize.Roles);
    }

    [Theory]
    [InlineData(typeof(FranchisesController), "Create")]
    [InlineData(typeof(FranchisesController), "Update")]
    [InlineData(typeof(FranchisesController), "Deactivate")]
    [InlineData(typeof(ProductsController), "Create")]
    [InlineData(typeof(ProductsController), "Update")]
    [InlineData(typeof(ProductsController), "Deactivate")]
    [InlineData(typeof(InventoryController), "AdjustStock")]
    public void MasterDataWriteEndpoints_Should_RequireAdminRole(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName)!;
        var authorize = Assert.Single(method.GetCustomAttributes(typeof(AuthorizeAttribute), true)
            .Cast<AuthorizeAttribute>());

        Assert.Equal("Admin", authorize.Roles);
    }

    [Theory]
    [InlineData(typeof(FranchisesController), "GetAll")]
    [InlineData(typeof(ProductsController), "GetByFranchise")]
    public void PublicCatalogReadEndpoints_Should_NotRequireAdminRole(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName)!;

        var attributes = method.GetCustomAttributes(typeof(AuthorizeAttribute), true)
            .Cast<AuthorizeAttribute>();

        Assert.DoesNotContain(attributes, attribute => attribute.Roles == "Admin");
    }

    [Fact]
    public void AdminFranchiseListing_Should_RequireAdminRole()
    {
        var method = typeof(FranchisesController).GetMethod("GetAllForAdmin")!;
        var authorize = Assert.Single(method.GetCustomAttributes(typeof(AuthorizeAttribute), true)
            .Cast<AuthorizeAttribute>());

        Assert.Equal("Admin", authorize.Roles);
    }

    [Fact]
    public void AdminProductListing_Should_RequireAdminRole()
    {
        var method = typeof(ProductsController).GetMethod("GetAllForAdmin")!;
        var authorize = Assert.Single(method.GetCustomAttributes(typeof(AuthorizeAttribute), true)
            .Cast<AuthorizeAttribute>());

        Assert.Equal("Admin", authorize.Roles);
    }

    [Fact]
    public void InventoryListing_Should_RequireAdminRoleBecauseItIncludesReservedQuantities()
    {
        var method = typeof(InventoryController).GetMethod("GetInventory")!;
        var authorize = Assert.Single(method.GetCustomAttributes(typeof(AuthorizeAttribute), true)
            .Cast<AuthorizeAttribute>());

        Assert.Equal("Admin", authorize.Roles);
    }

    [Fact]
    public void InventoryAdjustment_Should_RequireIfMatchAndDocumentPreconditionFailure()
    {
        var method = typeof(InventoryController).GetMethod("AdjustStock")!;
        var etagParameter = Assert.Single(method.GetParameters(), parameter => parameter.Name == "ifMatch");
        Assert.Contains(etagParameter.GetCustomAttributes(typeof(FromHeaderAttribute), true)
            .Cast<FromHeaderAttribute>(), attribute => attribute.Name == "If-Match");
        Assert.Contains(method.GetCustomAttributes(typeof(ProducesResponseTypeAttribute), true)
            .Cast<ProducesResponseTypeAttribute>(), attribute => attribute.StatusCode == StatusCodes.Status412PreconditionFailed);
    }

    [Fact]
    public async Task InventoryAdjustment_ShouldRejectMissingIfMatch()
    {
        var controller = new InventoryController(null!, null!, null!, NullLogger<InventoryController>.Instance);
        var result = await controller.AdjustStock(
            new AdjustInventoryStockRequest { OnHandQuantity = 0 },
            null,
            CancellationToken.None);

        Assert.Equal(StatusCodes.Status400BadRequest, Assert.IsType<BadRequestObjectResult>(result.Result).StatusCode);
    }

    [Fact]
    public async Task Checkout_ShouldRequireIdempotencyHeaderEvenWhenBodyKeyExists()
    {
        var controller = new OrdersController(null!, null!, null!, null!, null!, NullLogger<OrdersController>.Instance)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };
        controller.HttpContext.Request.Path = "/api/v1/orders/checkout";

        var result = await controller.Checkout(null, new CheckoutRequest("address-1", "body-key", 10m), CancellationToken.None);

        Assert.Equal(StatusCodes.Status400BadRequest, Assert.IsType<BadRequestObjectResult>(result.Result).StatusCode);
    }

    [Fact]
    public void InventoryAdjustmentRequest_Should_Not_AcceptCallerSuppliedAuditActor()
    {
        Assert.Null(typeof(AdjustInventoryStockRequest).GetProperty("ChangedBy"));
    }

    [Fact]
    public void ShippingRatesController_Should_RequireAdminRoleForMutations()
    {
        var createMethod = typeof(ShippingRatesController).GetMethod("Create")!;
        var authorize = Assert.Single(createMethod.GetCustomAttributes(typeof(AuthorizeAttribute), true)
            .Cast<AuthorizeAttribute>());

        Assert.Equal("Admin", authorize.Roles);
    }

    [Theory]
    [InlineData(typeof(FranchisesController), "GetAdminPage")]
    [InlineData(typeof(ProductsController), "GetAllForAdmin")]
    [InlineData(typeof(InventoryController), "GetAdminPage")]
    [InlineData(typeof(ShippingRatesController), "GetAdminPage")]
    [InlineData(typeof(OrderFulfilmentController), "GetAllForAdmin")]
    public void AdminTableListings_ShouldDefaultToTenRowsAndRequireAdminRole(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName)!;
        var pageSize = Assert.Single(method.GetParameters(), parameter => parameter.Name == "pageSize");
        var authorize = method.DeclaringType == typeof(OrderFulfilmentController)
            ? Assert.Single(method.DeclaringType.GetCustomAttributes(typeof(AuthorizeAttribute), true).Cast<AuthorizeAttribute>())
            : Assert.Single(method.GetCustomAttributes(typeof(AuthorizeAttribute), true).Cast<AuthorizeAttribute>());

        Assert.Equal(10, pageSize.DefaultValue);
        Assert.Equal("Admin", authorize.Roles);
    }
}
