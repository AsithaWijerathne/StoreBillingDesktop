using StoreBilling.Application.DTOs;

namespace StoreBilling.Application.Abstractions;

/// <summary>
/// Authenticates terminal operators by PIN.
/// </summary>
public interface IPinAuthService
{
    AuthResultDto Authenticate(string pin);
}
