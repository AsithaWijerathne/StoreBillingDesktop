using StoreBilling.Application.Abstractions;
using StoreBilling.Application.DTOs;
using StoreBilling.Domain.Common;

namespace StoreBilling.Application.UseCases.Auth;

/// <summary>
/// Authenticates a store employee using their unique 8-digit ID.
/// </summary>
public sealed class AuthenticatePinUseCase(IPinAuthService pinAuthService)
{
    public async Task<Result<AuthResultDto>> ExecuteAsync(string employeeCode, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(employeeCode))
        {
            return Result.Failure<AuthResultDto>(
                Error.Validation("Auth.EmptyCode", "Please enter your 8-digit employee ID."));
        }

        var auth = await pinAuthService.AuthenticateAsync(employeeCode.Trim(), cancellationToken);
        if (!auth.IsAuthenticated)
        {
            return Result.Failure<AuthResultDto>(
                Error.Validation("Auth.InvalidCode", "Invalid or inactive Employee ID. Access Denied."));
        }

        return Result.Success(auth);
    }
}
