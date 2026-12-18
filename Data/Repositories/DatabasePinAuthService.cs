using System.Threading;
using System.Threading.Tasks;
using StoreBilling.Application.Abstractions;
using StoreBilling.Application.DTOs;

namespace StoreBillingDesktop.Data.Repositories;

/// <summary>
/// Authenticates employees against the database using their unique 8-digit EmployeeCode.
/// </summary>
public sealed class DatabasePinAuthService(IEmployeeRepository employeeRepository) : IPinAuthService
{
    public async Task<AuthResultDto> AuthenticateAsync(string employeeCode, CancellationToken cancellationToken = default)
    {
        var employee = await employeeRepository.GetByCodeAsync(employeeCode, cancellationToken);
        if (employee is null || !employee.IsActive)
        {
            return new AuthResultDto(false, false);
        }

        var hasAdminAccess = employee.IsSuperAdmin || employee.CanManageInventory || employee.CanManageEmployees;
        return new AuthResultDto(
            IsAuthenticated: true,
            IsAdmin: hasAdminAccess,
            EmployeeId: employee.Id,
            EmployeeName: employee.FullName,
            IsSuperAdmin: employee.IsSuperAdmin,
            CanManageInventory: employee.IsSuperAdmin || employee.CanManageInventory,
            CanConfigureDiscounts: employee.IsSuperAdmin || employee.CanConfigureDiscounts,
            CanManageEmployees: employee.IsSuperAdmin || employee.CanManageEmployees);
    }
}
