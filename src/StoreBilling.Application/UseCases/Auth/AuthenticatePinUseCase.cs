using StoreBilling.Application.Abstractions;
using StoreBilling.Application.DTOs;
using StoreBilling.Domain.Common;

namespace StoreBilling.Application.UseCases.Auth;

/// <summary>
/// Authenticates a store operator using their terminal PIN.
/// </summary>
public sealed class AuthenticatePinUseCase(IPinAuthService pinAuthService)
{
    public Result<AuthResultDto> Execute(string pin)
    {
        if (string.IsNullOrWhiteSpace(pin))
        {
            return Result.Failure<AuthResultDto>(
                Error.Validation("Auth.EmptyPin", "Please enter your PIN."));
        }

        var auth = pinAuthService.Authenticate(pin.Trim());
        if (!auth.IsAuthenticated)
        {
            return Result.Failure<AuthResultDto>(
                Error.Validation("Auth.InvalidPin", "Incorrect PIN. Access Denied."));
        }

        return Result.Success(auth);
    }
}
