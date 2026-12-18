using StoreBilling.Application.DTOs;

namespace StoreBilling.Application.Abstractions;

/// <summary>
/// Authenticates terminal operators by their 8-digit employee ID.
/// </summary>
public interface IPinAuthService
{
    Task<AuthResultDto> AuthenticateAsync(string employeeCode, CancellationToken cancellationToken = default);
}
