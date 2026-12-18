namespace StoreBilling.Application.DTOs;

/// <summary>
/// Data transfer object representing a loyalty customer.
/// </summary>
public sealed record CustomerDto(
    int Id,
    string PhoneNumber,
    string Name,
    int LoyaltyPoints);
