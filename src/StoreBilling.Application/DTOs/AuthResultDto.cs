namespace StoreBilling.Application.DTOs;

/// <summary>
/// Response payload for PIN authentication.
/// </summary>
public sealed record AuthResultDto(
    bool IsAuthenticated,
    bool IsAdmin);
