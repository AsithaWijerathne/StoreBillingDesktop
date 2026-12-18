using StoreBilling.Application.DTOs;

namespace StoreBilling.Application.Abstractions;

/// <summary>
/// Persistence abstraction for store employees and their permissions.
/// </summary>
public interface IEmployeeRepository
{
    Task<IReadOnlyList<EmployeeDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<EmployeeDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<EmployeeDto?> GetByCodeAsync(string employeeCode, CancellationToken cancellationToken = default);

    Task<bool> CodeExistsAsync(string employeeCode, CancellationToken cancellationToken = default);

    Task<EmployeeDto> AddAsync(
        string fullName,
        string employeeCode,
        bool canManageInventory,
        bool canConfigureDiscounts,
        bool canManageEmployees,
        DateTime createdAt,
        CancellationToken cancellationToken = default);

    Task<EmployeeDto?> UpdatePermissionsAsync(
        UpdateEmployeePermissionsRequestDto request,
        CancellationToken cancellationToken = default);
}
