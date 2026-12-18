namespace StoreBilling.Application.DTOs;

/// <summary>
/// Data transfer object summarizing daily sales metrics.
/// </summary>
public sealed record DailySalesSummaryDto(
    DateOnly Date,
    int OrderCount,
    decimal GrossSales,
    decimal TotalDiscount,
    decimal TotalTax,
    decimal NetSales);
