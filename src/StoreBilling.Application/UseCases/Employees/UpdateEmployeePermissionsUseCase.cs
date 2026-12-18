using StoreBilling.Application.Abstractions;
using StoreBilling.Application.DTOs;
using StoreBilling.Domain.Common;

namespace StoreBilling.Application.UseCases.Employees;

/// <summary>
/// Updates an employee's feature permissions and active status.
/// </summary>
public sealed class UpdateEmployeePermissionsUseCase(IEmployeeRepository employeeRepository)
{
    public async Task<Result<EmployeeDto>> ExecuteAsync(
        UpdateEmployeePermissionsRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var existing = await employeeRepository.GetByIdAsync(request.EmployeeId, cancellationToken);
        if (existing is null)
        {
            return Result.Failure<EmployeeDto>(
                Error.NotFound("Employee.NotFound", "Employee not found."));
        }

        if (existing.IsSuperAdmin && !request.IsActive)
        {
            return Result.Failure<EmployeeDto>(
                Error.Validation("Employee.CannotDeactivateSuperAdmin", "The Super Admin account cannot be deactivated."));
        }

        var updated = await employeeRepository.UpdatePermissionsAsync(request, cancellationToken);
        return updated is null
            ? Result.Failure<EmployeeDto>(Error.NotFound("Employee.NotFound", "Employee not found."))
            : Result.Success(updated);
    }
}
