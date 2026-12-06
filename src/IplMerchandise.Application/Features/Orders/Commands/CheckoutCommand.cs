using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;

namespace IplMerchandise.Application.Features.Orders.Commands;

/// <summary>Represents a COD checkout request.</summary>
public sealed record CheckoutCommand(string CustomerId, string IdempotencyKey, string AddressId, decimal? AcceptedSubtotal = null);

/// <summary>Represents the result of a successful checkout.</summary>
public sealed record CheckoutResult(Order Order, decimal Subtotal, decimal ShippingCharge, decimal GrandTotal);

/// <summary>Coordinates durable, idempotent cross-franchise checkout.</summary>
/// <remarks>Initializes the checkout coordinator.</remarks>
public sealed class CheckoutCommandHandler(ICustomerRepository customerRepository, ICartRepository cartRepository, ICartMutationLock cartMutationLock, IProductRepository productRepository, IInventoryRepository inventoryRepository, IInventoryReservationRepository reservationRepository, IShippingRateRepository shippingRateRepository, IOrderRepository orderRepository, IIdempotencyRepository idempotencyRepository, ILogger<CheckoutCommandHandler> logger)
{
    private readonly ICustomerRepository _customerRepository = customerRepository;
    private readonly ICartRepository _cartRepository = cartRepository;
    private readonly ICartMutationLock _cartMutationLock = cartMutationLock;
    private readonly IProductRepository _productRepository = productRepository;
    private readonly IInventoryRepository _inventoryRepository = inventoryRepository;
    private readonly IInventoryReservationRepository _reservationRepository = reservationRepository;
    private readonly IShippingRateRepository _shippingRateRepository = shippingRateRepository;
    private readonly IOrderRepository _orderRepository = orderRepository;
    private readonly IIdempotencyRepository _idempotencyRepository = idempotencyRepository;
    private readonly ILogger<CheckoutCommandHandler> _logger = logger;

    /// <summary>Executes checkout and compensates failed cross-franchise reservations.</summary>
    public async Task<CheckoutResult> Handle(CheckoutCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.CustomerId);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.IdempotencyKey);

        if (command.IdempotencyKey.Length > 128)
            throw new ArgumentOutOfRangeException(nameof(command.IdempotencyKey), "Idempotency keys cannot exceed 128 characters.");

        ArgumentException.ThrowIfNullOrWhiteSpace(command.AddressId);

        if (command.AcceptedSubtotal is < 0 ||
            (command.AcceptedSubtotal.HasValue && decimal.Round(command.AcceptedSubtotal.Value, 2) != command.AcceptedSubtotal.Value))
            throw new ArgumentOutOfRangeException(nameof(command.AcceptedSubtotal));

        await using var workflowLease = await _cartMutationLock.AcquireAsync(command.CustomerId, cancellationToken);
        var fingerprint = CreateFingerprint(command);

        var existing = await _idempotencyRepository.GetAsync(command.CustomerId, command.IdempotencyKey, cancellationToken);
        if (existing is not null)
        {
            if (!string.Equals(existing.RequestFingerprint, fingerprint, StringComparison.Ordinal))
                throw new InvalidOperationException("The idempotency key was already used with a different checkout request.");

            if (existing.Status == IdempotencyStatus.Completed)
            {
                if (string.IsNullOrWhiteSpace(existing.ResourceId))
                    throw new InvalidOperationException("The completed checkout has no associated order.");

                var completedOrder = await _orderRepository.GetByIdAsync(command.CustomerId, existing.ResourceId, cancellationToken);

                if (completedOrder is null)
                    throw new InvalidOperationException("The checkout order could not be recovered.");

                _logger.LogInformation("Checkout idempotent retry returned the previously completed order.");
                return new CheckoutResult(completedOrder, completedOrder.Subtotal, completedOrder.ShippingCharge, completedOrder.GrandTotal);
            }
            if (existing.Status == IdempotencyStatus.Processing)
                throw new InvalidOperationException("A checkout request with this idempotency key is already in progress.");

            if (existing.Status == IdempotencyStatus.Failed)
                existing.Retry();
        }

        var customer = await _customerRepository.GetByIdAsync(command.CustomerId, cancellationToken)
            ?? throw new KeyNotFoundException("The customer was not found.");

        if (!customer.IsActive)
            throw new InvalidOperationException("The customer account is inactive.");

        if (string.IsNullOrWhiteSpace(customer.PhoneNumber))
            throw new InvalidOperationException("Add a valid Indian mobile number to your customer profile before checkout.");

        var cart = await _cartRepository.GetByCustomerIdAsync(command.CustomerId, cancellationToken)
            ?? throw new InvalidOperationException("The shopping cart was not found.");

        if (cart.Items.Count == 0)
            throw new InvalidOperationException("Cannot checkout an empty cart.");

        if (cart.CheckoutIdempotencyKey is not null &&
            !string.Equals(cart.CheckoutIdempotencyKey, command.IdempotencyKey, StringComparison.Ordinal))
            throw new InvalidOperationException("The cart is already being checked out.");

        var address = customer.Addresses.FirstOrDefault(item => item.Id == command.AddressId)
            ?? throw new InvalidOperationException("The shipping address does not belong to the customer.");

        var shippingAddress = new OrderShippingAddress(
            customer.FullName,
            customer.PhoneNumber,
            address.AddressLine1,
            address.AddressLine2,
            address.City,
            address.StateCode,
            address.PostalCode);

        var shippingRate = await _shippingRateRepository.GetByStateCodeAsync(address.StateCode, cancellationToken);
        if (shippingRate is null || !shippingRate.IsActive)
            throw new InvalidOperationException("A shipping rate is not available for the destination state.");

        var orderItems = await BuildOrderItemsAsync(cart, cancellationToken);
        var reservations = new List<InventoryReservation>();
        var currentSubtotal = orderItems.Sum(item => item.TotalPrice);

        if (currentSubtotal != cart.TotalAmount && !command.AcceptedSubtotal.HasValue)
            throw new InvalidOperationException("The cart price changed. Review the current total and confirm it before checkout.");

        if (command.AcceptedSubtotal.HasValue && command.AcceptedSubtotal.Value != currentSubtotal)
            throw new InvalidOperationException("The cart price changed. Review the current total and confirm it before checkout.");

        var orderNumber = CreateOrderNumber();
        var order = new Order(command.CustomerId, orderNumber, orderItems, shippingAddress, shippingRate.ShippingCharge);
        var idempotency = existing ?? new IdempotencyRecord(command.CustomerId, command.IdempotencyKey, fingerprint, TimeSpan.FromDays(7));

        idempotency.SetCartETag(cart.ETag);

        if (existing is null)
        {
            var created = await _idempotencyRepository.CreateAsync(idempotency, cancellationToken);

            if (!created)
                throw new InvalidOperationException("A concurrent checkout request is already using this idempotency key.");
        }
        idempotency.Begin(order.Id);
        await _idempotencyRepository.SaveAsync(idempotency, cancellationToken);

        await workflowLease.EnsureValidAsync();
        cart.ClaimForCheckout(command.IdempotencyKey);

        try
        {
            await _cartRepository.SaveAsync(cart, cancellationToken);
        }
        catch (StaleWriteException)
        {
            idempotency.Fail(order.Id);
            await _idempotencyRepository.SaveAsync(idempotency, cancellationToken);
            throw;
        }

        idempotency.SetCartETag(cart.ETag);
        await _idempotencyRepository.SaveAsync(idempotency, cancellationToken);

        await ReserveInventoryAsync(order, idempotency, reservations, workflowLease, cancellationToken);

        await workflowLease.EnsureValidAsync();
        order.Confirm();

        try
        {
            await _orderRepository.AddAsync(order, order.StatusHistory, cancellationToken);
        }
        catch (Exception exception)
        {
            var compensationFailure = await TryReleaseReservationsAsync(reservations, cancellationToken);
            if (compensationFailure is null)
            {
                _logger.LogWarning(
                    "Order persistence failed during checkout; reservations were released. FailureType: {FailureType}; ReservationCount: {ReservationCount}",
                    exception.GetType().Name,
                    reservations.Count);
            }
            else
            {
                _logger.LogError(
                    "Order persistence failed and checkout compensation was incomplete. FailureType: {FailureType}; CompensationFailureType: {CompensationFailureType}; ReservationCount: {ReservationCount}; ReconciliationRequired: {ReconciliationRequired}",
                    exception.GetType().Name,
                    compensationFailure.GetType().Name,
                    reservations.Count,
                    true);
            }

            idempotency.Fail(order.Id);
            await _idempotencyRepository.SaveAsync(idempotency, cancellationToken);
            throw;
        }

        foreach (var reservation in reservations)
        {
            await workflowLease.EnsureValidAsync();
            await _reservationRepository.CommitAsync(reservation, cancellationToken);
        }

        await workflowLease.EnsureValidAsync();
        if (string.Equals(cart.CheckoutIdempotencyKey, idempotency.IdempotencyKey, StringComparison.Ordinal) &&
            ETagsMatch(cart.ETag, idempotency.CartETag))
        {
            cart.CompleteCheckout(idempotency.IdempotencyKey);
            await _cartRepository.SaveAsync(cart, cancellationToken);
        }

        idempotency.Complete(order.Id);
        await _idempotencyRepository.SaveAsync(idempotency, cancellationToken);

        _logger.LogInformation(
            "Checkout completed. ItemCount: {ItemCount}; ReservationCount: {ReservationCount}",
            order.Items.Count,
            reservations.Count);
        return new CheckoutResult(order, order.Subtotal, order.ShippingCharge, order.GrandTotal);
    }

    private async Task<List<OrderItem>> BuildOrderItemsAsync(
        IplMerchandise.Domain.Entities.Cart cart,
        CancellationToken cancellationToken)
    {
        var orderItems = new List<OrderItem>(cart.Items.Count);

        foreach (var cartItem in cart.Items)
        {
            var line = $"product '{cartItem.ProductId}', variant '{cartItem.VariantId}'";
            if (string.IsNullOrWhiteSpace(cartItem.FranchiseId))
                throw new InvalidOperationException($"Cart {line} is missing franchise information.");

            var product = await _productRepository.GetByIdAsync(cartItem.FranchiseId, cartItem.ProductId, cancellationToken);
            if (product is null || !product.IsActive)
                throw new InvalidOperationException($"Cart {line} is unavailable or inactive.");

            var variant = product.Variants.FirstOrDefault(item => item.Id == cartItem.VariantId);
            if (variant is null || !variant.IsActive)
                throw new InvalidOperationException($"Cart {line} has an unavailable or inactive variant.");

            if (variant.EditionSize.HasValue && cartItem.Quantity > 1)
                throw new InvalidOperationException("Limited-edition items are limited to 1 per cart. Please reduce the quantity to 1.");

            var inventory = await _inventoryRepository.GetByProductAndVariantAsync(
                cartItem.FranchiseId,
                cartItem.ProductId,
                cartItem.VariantId,
                cancellationToken);

            if (inventory is null || inventory.SellableQuantity < cartItem.Quantity)
                throw new InvalidOperationException($"Insufficient inventory for cart {line}; requested {cartItem.Quantity}, available {inventory?.SellableQuantity ?? 0}.");

            orderItems.Add(new OrderItem(
                cartItem.FranchiseId,
                product.Id,
                product.Name,
                variant.Id,
                variant.SKU,
                variant.Size ?? "Standard",
                cartItem.Quantity,
                product.Price));
        }

        return orderItems;
    }

    private async Task ReserveInventoryAsync(
        Order order,
        IdempotencyRecord idempotency,
        List<InventoryReservation> reservations,
        ICartMutationLockLease workflowLease,
        CancellationToken cancellationToken)
    {
        foreach (var orderItem in order.Items)
        {
            await workflowLease.EnsureValidAsync();
            var reservation = await _reservationRepository.ReserveAsync(
                orderItem.FranchiseId,
                orderItem.ProductId,
                order.Id,
                orderItem.VariantId,
                orderItem.Quantity,
                cancellationToken);
            if (reservation is not null)
            {
                reservations.Add(reservation);
                continue;
            }

            var compensationFailure = await TryReleaseReservationsAsync(reservations, cancellationToken);
            _logger.LogWarning(
                "Checkout inventory reservation failed. CompensationCompleted: {CompensationCompleted}; ReservationCount: {ReservationCount}; CompensationFailureType: {CompensationFailureType}",
                compensationFailure is null,
                reservations.Count,
                compensationFailure?.GetType().Name);
            idempotency.Fail(order.Id);
            await _idempotencyRepository.SaveAsync(idempotency, cancellationToken);
            throw compensationFailure is null
                ? new InvalidOperationException($"Inventory reservation failed for product '{orderItem.ProductId}', variant '{orderItem.VariantId}' in franchise '{orderItem.FranchiseId}'. Earlier reservations were released.")
                : new InvalidOperationException($"Inventory reservation failed for product '{orderItem.ProductId}', variant '{orderItem.VariantId}' in franchise '{orderItem.FranchiseId}', and earlier reservations could not all be released. The failure is durable for reconciliation.", compensationFailure);
        }
    }

    private async Task<Exception?> TryReleaseReservationsAsync(IReadOnlyCollection<InventoryReservation> reservations, CancellationToken cancellationToken)
    {
        Exception? firstFailure = null;

        foreach (var reservation in reservations.Where(item => item.Status == InventoryReservationStatus.Reserved))
        {
            try
            {
                await _reservationRepository.ReleaseAsync(reservation, cancellationToken);
            }
            catch (Exception exception)
            {
                firstFailure ??= exception;
            }
        }

        return firstFailure;
    }

    private static bool ETagsMatch(string? currentETag, string? expectedETag) =>
        !string.IsNullOrWhiteSpace(currentETag) &&
        !string.IsNullOrWhiteSpace(expectedETag) &&
        string.Equals(currentETag.Trim().Trim('"'), expectedETag.Trim().Trim('"'), StringComparison.Ordinal);

    private static string CreateFingerprint(CheckoutCommand command)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes($"{command.CustomerId}|{command.AddressId}|{command.AcceptedSubtotal?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "legacy"}"));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    private static string CreateOrderNumber()
    {
        const string alphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        var suffix = new char[10];
        for (var index = 0; index < suffix.Length; index++)
            suffix[index] = alphabet[RandomNumberGenerator.GetInt32(alphabet.Length)];

        return $"IPL-{DateTime.UtcNow:yyyyMMdd}-{new string(suffix)}";
    }
}
