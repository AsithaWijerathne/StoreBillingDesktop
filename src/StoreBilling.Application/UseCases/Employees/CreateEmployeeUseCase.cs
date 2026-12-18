using System.Security.Cryptography;
using StoreBilling.Application.Abstractions;
using StoreBilling.Application.DTOs;
using StoreBilling.Domain.Common;

namespace StoreBilling.Application.UseCases.Employees;

/// <summary>
/// Creates a new employee and assigns a cryptographically random unique 8-digit login ID.
/// </summary>
public sealed class CreateEmployeeUseCase(IEmployeeRepository employeeRepository, IClock clock)
{
    public async Task<Result<EmployeeDto>> ExecuteAsync(
        CreateEmployeeRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.FullName))
        {
            return Result.Failure<EmployeeDto>(
                Error.Validation("Employee.EmptyName", "Employee full name is required."));
        }

        var code = await GenerateUnique8DigitCodeAsync(cancellationToken);
        var created = await employeeRepository.AddAsync(
            request.FullName.Trim(),
            code,
            request.CanManageInventory,
            request.CanConfigureDiscounts,
            request.CanManageEmployees,
            clock.LocalNow,
            cancellationToken);

        return Result.Success(created);
    }

    private async Task<string> GenerateUnique8DigitCodeAsync(CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < 25; attempt++)
        {
            var candidate = RandomNumberGenerator.GetInt32(10_000_000, 100_000_000).ToString();
            if (!await employeeRepository.CodeExistsAsync(candidate, cancellationToken))
            {
                return candidate;
            }
        }

        throw new InvalidOperationException("Unable to generate a unique 8-digit employee ID.");
    }
}
