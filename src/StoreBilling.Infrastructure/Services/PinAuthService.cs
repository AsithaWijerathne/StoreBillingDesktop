using StoreBilling.Application.Abstractions;
using StoreBilling.Application.DTOs;

namespace StoreBilling.Infrastructure.Services;

/// <summary>
/// Default PIN authentication service for store terminal roles.
/// </summary>
public sealed class PinAuthService : IPinAuthService
{
    public AuthResultDto Authenticate(string pin) => pin switch
    {
        "1234" => new AuthResultDto(IsAuthenticated: true, IsAdmin: true),
        "0000" => new AuthResultDto(IsAuthenticated: true, IsAdmin: false),
        _ => new AuthResultDto(IsAuthenticated: false, IsAdmin: false)
    };
}
