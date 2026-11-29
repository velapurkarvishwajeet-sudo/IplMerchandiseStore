namespace IplMerchandise.Api.Contracts.Common;

/// <summary>Represents a successful operation result with a user-facing message.</summary>
public sealed record MessageResponse(string Message);

/// <summary>Represents the number of checkout workflows reconciled by an administrator.</summary>
public sealed record ReconciliationResponse(int ReconciledCount);

/// <summary>Represents the state code affected by a shipping-rate creation.</summary>
public sealed record StateCodeResponse(string StateCode);
