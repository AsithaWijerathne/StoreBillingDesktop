using StoreBilling.Application.Abstractions;
using StoreBilling.Application.DTOs;

namespace StoreBilling.Infrastructure.Services;

/// <summary>
/// Fallback in-memory PIN authentication service (used when DB auth is not registered, e.g., unit tests).
/// </summary>
public sealed class PinAuthService : IPinAuthService
{
    public Task<AuthResultDto> AuthenticateAsync(string employeeCode, CancellationToken cancellationToken = default)
    {
        var result = employeeCode switch
        {
            "12345678" or "1234" => new AuthResultDto(true, true, null, "Super Admin", true, true, true, true),
            "0000" => new AuthResultDto(true, false, null, "Cashier", false, false, false, false),
            _ => new AuthResultDto(false, false)
        };

        return Task.FromResult(result);
    }
}
