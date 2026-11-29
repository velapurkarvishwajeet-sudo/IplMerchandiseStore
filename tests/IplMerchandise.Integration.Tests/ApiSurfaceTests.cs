using IplMerchandise.Api.Contracts.Inventory;
using IplMerchandise.Api.Contracts.Orders;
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
    public void OrderFulfilmentController_Should_RequireAdminRole()
    {
        var controller = typeof(OrderFulfilmentController);
        var authorize = Assert.Single(controller.GetCustomAttributes(typeof(AuthorizeAttribute), true)
            .Cast<AuthorizeAttribute>());

        Assert.Equal("Admin", authorize.Roles);
    }

    [Theory]
    [InlineData(typeof(FranchisesController), "Create")]
    [InlineData(typeof(ProductsController), "Create")]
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

        Assert.DoesNotContain(method.GetCustomAttributes(typeof(AuthorizeAttribute), true)
            .Cast<AuthorizeAttribute>(), attribute => attribute.Roles == "Admin");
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
        var controller = new InventoryController(null!, null!);
        var result = await controller.AdjustStock(new AdjustInventoryStockRequest(), null, CancellationToken.None);

        Assert.Equal(StatusCodes.Status400BadRequest, Assert.IsType<BadRequestObjectResult>(result.Result).StatusCode);
    }

    [Fact]
    public async Task Checkout_ShouldRequireIdempotencyHeaderEvenWhenBodyKeyExists()
    {
        var controller = new OrdersController(null!, null!, null!, null!, null!)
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
}
