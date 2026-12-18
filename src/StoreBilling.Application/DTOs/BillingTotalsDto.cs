namespace StoreBilling.Application.DTOs;

/// <summary>
/// Data transfer object representing calculated bill totals.
/// </summary>
public sealed record BillingTotalsDto(
    decimal SubTotal,
    decimal DiscountAmount,
    decimal TaxAmount,
    decimal GrandTotal);
