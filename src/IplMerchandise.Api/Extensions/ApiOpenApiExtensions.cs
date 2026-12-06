using IplMerchandise.Api.Contracts.Orders;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace IplMerchandise.Api.Extensions;

public static class ApiOpenApiExtensions
{
    public static IServiceCollection AddApiOpenApi(this IServiceCollection services)
    {
        services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer((document, _, _) =>
            {
                var components = document.Components ??= new OpenApiComponents();
                components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
                components.SecuritySchemes["bearerAuth"] = new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    Description = "Supply the access token returned by the login endpoint."
                };
                document.Security ??= [];
                document.Security.Add(new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference("bearerAuth", document)] = []
                });
                return Task.CompletedTask;
            });
            options.AddSchemaTransformer((schema, context, _) =>
            {
                var schemaType = Nullable.GetUnderlyingType(context.JsonTypeInfo.Type) ?? context.JsonTypeInfo.Type;
                if (schemaType == typeof(decimal))
                {
                    schema.Format = "decimal";
                    schema.MultipleOf = 0.01m;
                    schema.Description = string.IsNullOrWhiteSpace(schema.Description)
                        ? "INR monetary value with at most two fractional digits, represented as a .NET decimal and serialized as a JSON number."
                        : $"{schema.Description} INR monetary value with at most two fractional digits, represented as a .NET decimal and serialized as a JSON number.";
                }
                else if (schemaType.IsEnum)
                {
                    schema.Description = EnumContractDescription(schemaType);
                }
                return Task.CompletedTask;
            });
            options.AddOperationTransformer(async (operation, context, cancellationToken) =>
            {
                await ApplyContractMetadataAsync(operation, context, cancellationToken);
                var metadata = context.Description.ActionDescriptor.EndpointMetadata;
                var authorization = metadata.OfType<IAuthorizeData>().ToArray();
                if (metadata.OfType<IAllowAnonymous>().Any() || authorization.Length == 0)
                {
                    operation.Security = [];
                    return;
                }

                operation.Security =
                [
                    new OpenApiSecurityRequirement
                    {
                        [new OpenApiSecuritySchemeReference("bearerAuth", context.Document)] = []
                    }
                ];

                var roles = authorization
                    .SelectMany(attribute => (attribute.Roles ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                    .Distinct(StringComparer.Ordinal)
                    .ToArray();
                if (roles.Length > 0)
                {
                    var roleRequirement = $"Requires one of these roles: {string.Join(", ", roles)}.";
                    operation.Description = string.IsNullOrWhiteSpace(operation.Description)
                        ? roleRequirement
                        : $"{operation.Description}{Environment.NewLine}{Environment.NewLine}{roleRequirement}";
                }

                operation.Responses ??= new OpenApiResponses();
                var problemSchema = await context.GetOrCreateSchemaAsync(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails), null, cancellationToken);
                AddProblemResponse(operation.Responses, "401", "Missing or invalid JWT bearer token.", problemSchema);
                AddProblemResponse(operation.Responses, "403", "Authenticated user lacks the required role.", problemSchema);
            });
        });

        return services;
    }

    private static void AddProblemResponse(OpenApiResponses responses, string statusCode, string description, OpenApiSchema problemSchema)
    {
        responses.TryAdd(statusCode, new OpenApiResponse
        {
            Description = description,
            Content = new Dictionary<string, OpenApiMediaType>
            {
                ["application/problem+json"] = new() { Schema = problemSchema }
            }
        });
    }

    private static void AddETagHeader(IOpenApiResponse response, string description) =>
        AddResponseHeader(response, "ETag", description);

    private static void AddResponseHeader(IOpenApiResponse response, string name, string description)
    {
        if (response is not OpenApiResponse mutableResponse)
            return;

        mutableResponse.Headers ??= new Dictionary<string, IOpenApiHeader>();
        mutableResponse.Headers[name] = new OpenApiHeader
        {
            Description = description,
            Schema = new OpenApiSchema { Type = JsonSchemaType.String }
        };
    }

    private static void SetParameterRequired(OpenApiOperation operation, IOpenApiParameter parameter, bool required, string description)
    {
        var index = operation.Parameters.IndexOf(parameter);
        if (index >= 0)
        {
            operation.Parameters[index] = new OpenApiParameter
            {
                Name = parameter.Name,
                In = parameter.In,
                Required = required,
                Description = description,
                Schema = parameter.Schema
            };
        }
    }

    private static void SetPageSize(
        OpenApiOperation operation,
        IOpenApiParameter parameter,
        int defaultPageSize = 20,
        int maximumPageSize = 100)
    {
        var index = operation.Parameters.IndexOf(parameter);
        if (index >= 0)
        {
            operation.Parameters[index] = new OpenApiParameter
            {
                Name = parameter.Name,
                In = parameter.In,
                Required = false,
                Description = $"Defaults to {defaultPageSize}; allowed range is 1–{maximumPageSize}.",
                Schema = new OpenApiSchema
                {
                    Type = JsonSchemaType.Integer,
                    Minimum = "1",
                    Maximum = maximumPageSize.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    Default = System.Text.Json.Nodes.JsonValue.Create(defaultPageSize)
                }
            };
        }
    }

    private static async Task ApplyContractMetadataAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        var path = context.Description.RelativePath?.Trim('/');
        if (path is null)
            return;

        var isV1 = path.StartsWith("api/v1/", StringComparison.OrdinalIgnoreCase);
        var actionName = context.Description.ActionDescriptor.RouteValues.TryGetValue("action", out var action) ? action : null;
        var isCartMutation = string.Equals(actionName, "AddItem", StringComparison.Ordinal) ||
            string.Equals(actionName, "UpdateItemQuantity", StringComparison.Ordinal) ||
            string.Equals(actionName, "RemoveItem", StringComparison.Ordinal) ||
            string.Equals(actionName, "ClearCart", StringComparison.Ordinal);

        if (isCartMutation)
        {
            var idempotencyParameter = operation.Parameters?.FirstOrDefault(parameter => parameter.Name.Equals("Idempotency-Key", StringComparison.OrdinalIgnoreCase));
            if (idempotencyParameter is not null)
                SetParameterRequired(operation, idempotencyParameter, true, "Required for every cart mutation. After a successful mutation, retrying the same key and payload returns HTTP 200 with a CartMutationResponse body containing the same operation message and current cart ETag; that ETag may differ from the original response. Reusing the key with a different payload returns 409. Do not reuse keys.");

            if (isV1)
            {
                var ifMatch = operation.Parameters?.FirstOrDefault(parameter => parameter.Name.Equals("If-Match", StringComparison.OrdinalIgnoreCase));
                var ifNoneMatch = operation.Parameters?.FirstOrDefault(parameter => parameter.Name.Equals("If-None-Match", StringComparison.OrdinalIgnoreCase));
                if (string.Equals(actionName, "AddItem", StringComparison.Ordinal))
                {
                    if (ifMatch is not null)
                        ifMatch.Description = "Required for an existing cart; mutually exclusive with If-None-Match.";
                    if (ifNoneMatch is not null)
                        ifNoneMatch.Description = "Required as * only when creating a missing cart; mutually exclusive with If-Match.";
                }
                else if (ifMatch is not null)
                {
                    SetParameterRequired(operation, ifMatch, true, "Required current strong cart ETag; missing or invalid values return 400 and stale values return 412.");
                }
                operation.Responses ??= new OpenApiResponses();
                var problemSchema = await context.GetOrCreateSchemaAsync(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails), null, cancellationToken);
                AddProblemResponse(operation.Responses, "412", "The supplied cart ETag is stale.", problemSchema);
            }
            else if (string.Equals(actionName, "UpdateItemQuantity", StringComparison.Ordinal) ||
                string.Equals(actionName, "RemoveItem", StringComparison.Ordinal) ||
                string.Equals(actionName, "ClearCart", StringComparison.Ordinal))
            {
                var ifMatch = operation.Parameters?.FirstOrDefault(parameter => parameter.Name.Equals("If-Match", StringComparison.OrdinalIgnoreCase));
                if (ifMatch is not null)
                    ifMatch.Description = "Optional on the legacy route for backward compatibility. When supplied, it must be the current strong cart ETag; stale values return 412.";
            }

            if (operation.Responses is not null && operation.Responses.TryGetValue("200", out var cartResponse))
                AddETagHeader(cartResponse, "Current quoted strong cart ETag; omitted when the response body's etag is null.");
        }

        if (path.Equals("api/v1/cart", StringComparison.OrdinalIgnoreCase) && operation.Responses?.TryGetValue("200", out var getCartResponse) == true)
            AddETagHeader(getCartResponse, "Current quoted strong cart ETag; omitted when the response body's etag is null.");

        if ((path.EndsWith("/price", StringComparison.OrdinalIgnoreCase) || path.Equals("api/inventory/adjustments", StringComparison.OrdinalIgnoreCase) || path.Equals("api/v1/inventory/adjustments", StringComparison.OrdinalIgnoreCase)) &&
            operation.Parameters?.FirstOrDefault(parameter => parameter.Name.Equals("If-Match", StringComparison.OrdinalIgnoreCase)) is { } conditionalHeader)
        {
            SetParameterRequired(operation, conditionalHeader, true, "Required current strong entity-tag. Missing/invalid values return 400; stale values return 412.");
            if (operation.Responses?.TryGetValue("200", out var conditionalResponse) == true)
                AddETagHeader(conditionalResponse, "New quoted strong entity-tag; use it for the next conditional update.");
        }

        if (path.EndsWith("/checkout", StringComparison.OrdinalIgnoreCase))
        {
            var keyHeader = operation.Parameters?.FirstOrDefault(parameter => parameter.Name.Equals("Idempotency-Key", StringComparison.OrdinalIgnoreCase));
            if (isV1 && keyHeader is not null)
                SetParameterRequired(operation, keyHeader, true, "Required on v1. If a body idempotencyKey is also supplied, it must match exactly or checkout returns 400.");
            if (keyHeader is not null)
                keyHeader.Description = isV1
                    ? "Required on v1. If a body idempotencyKey is also supplied, it must match exactly or checkout returns 400."
                    : "Legacy compatibility: supply the key in this header or the request body; at least one source is required, and if both are sent they must match exactly.";
            operation.Description = $"{operation.Description}{Environment.NewLine}{Environment.NewLine}The server recalculates current prices and stock and never trusts client-submitted prices. acceptedSubtotal may be omitted or null while current prices match the cart's saved price snapshots; if the current subtotal differs, provide the exact server-calculated current subtotal as customer acknowledgement. Missing acknowledgement or any supplied amount that does not match returns 409 without creating an order. Checkout also returns 409 if the cart contains more than one unit of a variant with a non-null editionSize. After a client timeout, retry with the same key and exact payload. Completed checkout retries return the original order; a concurrent Processing request or different payload returns 409. Expiring idempotency records use Cosmos TTL; processing checkouts are retained for recovery, so keys must not be intentionally reused.";
        }

        var isAdminTableListing =
            path.EndsWith("/admin/page", StringComparison.OrdinalIgnoreCase) ||
            path.Equals("api/products/admin", StringComparison.OrdinalIgnoreCase) ||
            path.Equals("api/v1/products/admin", StringComparison.OrdinalIgnoreCase) ||
            path.Equals("api/admin/orders", StringComparison.OrdinalIgnoreCase) ||
            path.Equals("api/v1/admin/orders", StringComparison.OrdinalIgnoreCase);
        if (isAdminTableListing)
        {
            var pageSize = operation.Parameters?.FirstOrDefault(parameter =>
                parameter.Name.Equals("pageSize", StringComparison.OrdinalIgnoreCase));
            if (pageSize is not null)
                SetPageSize(operation, pageSize, defaultPageSize: 10, maximumPageSize: 50);
            var token = operation.Parameters?.FirstOrDefault(parameter =>
                parameter.Name.Equals("continuationToken", StringComparison.OrdinalIgnoreCase));
            if (token is not null)
                token.Description = "Opaque cursor for the next Admin table page. Reuse unchanged with the same filters and page size; do not construct or modify it.";
        }

        if (string.Equals(actionName, "GetMyOrders", StringComparison.Ordinal))
        {
            var pageSize = operation.Parameters?.FirstOrDefault(parameter => parameter.Name.Equals("pageSize", StringComparison.OrdinalIgnoreCase));
            if (pageSize is not null)
                SetPageSize(operation, pageSize);
            var token = operation.Parameters?.FirstOrDefault(parameter => parameter.Name.Equals("continuationToken", StringComparison.OrdinalIgnoreCase));
            if (token is not null)
                token.Description = "Opaque Cosmos cursor. Reuse unchanged with pageSize, fromUtc, toUtc and the stable newest-first sort; invalid or mismatched tokens return 400.";
            foreach (var dateName in new[] { "fromUtc", "toUtc" })
            {
                var dateParameter = operation.Parameters?.FirstOrDefault(parameter => parameter.Name.Equals(dateName, StringComparison.OrdinalIgnoreCase));
                if (dateParameter is not null)
                    dateParameter.Description = "Inclusive UTC RFC 3339 timestamp ending in Z. Non-UTC values and fromUtc later than toUtc return 400.";
            }
            var responseSchemaType = isV1 ? typeof(OrderListingResponse) : typeof(List<OrderResponse>);
            var orderListSchema = await context.GetOrCreateSchemaAsync(responseSchemaType, null, cancellationToken);
            if (operation.Responses?.TryGetValue("200", out var listResponse) == true &&
                listResponse is OpenApiResponse mutableListResponse && mutableListResponse.Content is not null)
            {
                mutableListResponse.Content.Remove("text/plain");
                foreach (var mediaType in mutableListResponse.Content.Keys
                             .Where(type => type.Equals("application/json", StringComparison.OrdinalIgnoreCase) ||
                                            type.Equals("text/json", StringComparison.OrdinalIgnoreCase))
                             .ToArray())
                {
                    mutableListResponse.Content[mediaType] = new OpenApiMediaType { Schema = orderListSchema };
                }
                mutableListResponse.Content["application/json"] = new OpenApiMediaType { Schema = orderListSchema };
                mutableListResponse.Description = isV1
                    ? "Paged customer order history, sorted by CreatedAtUtc descending then order ID descending."
                    : "Legacy JSON array response, sorted newest-first. Pagination parameters return the array with the next cursor in X-Next-Continuation-Token; application/json and text/json use the same array schema.";
                if (!isV1)
                    AddResponseHeader(mutableListResponse, "X-Next-Continuation-Token", "Opaque cursor for the next order page; omitted when there are no more results. Send it unchanged with the same pageSize, fromUtc, and toUtc filters.");
            }
        }

        if (path.Equals("api/v1/products", StringComparison.OrdinalIgnoreCase))
        {
            var pageSize = operation.Parameters?.FirstOrDefault(parameter => parameter.Name.Equals("pageSize", StringComparison.OrdinalIgnoreCase));
            if (pageSize is not null)
                SetPageSize(operation, pageSize);
            var token = operation.Parameters?.FirstOrDefault(parameter => parameter.Name.Equals("continuationToken", StringComparison.OrdinalIgnoreCase));
            if (token is not null)
                token.Description = "Opaque Cosmos cursor. Reuse unchanged with all filters, pageSize and stable name/ID ordering; invalid or mismatched tokens return 400.";
        }
    }

    private static string EnumContractDescription(Type enumType) => enumType == typeof(OrderStatus)
        ? "OrderStatus numeric mapping: Pending=0, Confirmed=1, Processing=2, Packed=3, Shipped=4, Delivered=5, Cancelled=6."
        : enumType == typeof(InventoryChangeReason)
            ? "InventoryChangeReason numeric mapping: InitialStock=1, Purchase=2, OrderCancellation=3, ManualAdjustment=4, DamagedStock=5, StockReconciliation=6, ReturnReceived=7."
            : enumType == typeof(PriceChangeReason)
                ? "PriceChangeReason numeric mapping: AdministrativeUpdate=1, CatalogueUpdate=2."
                : enumType == typeof(PaymentMethod)
                    ? "PaymentMethod numeric mapping: CashOnDelivery=1."
                    : enumType == typeof(PaymentStatus)
                        ? "PaymentStatus numeric mapping: Pending=1, Paid=2."
                        : $"Allowed {enumType.Name} values and their numeric enum mappings.";
}
