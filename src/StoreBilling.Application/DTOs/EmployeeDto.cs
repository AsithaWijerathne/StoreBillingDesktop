namespace StoreBilling.Application.DTOs;

/// <summary>
/// Data transfer object representing a store employee and their feature permissions.
/// </summary>
public sealed record EmployeeDto(
    int Id,
    string FullName,
    string EmployeeCode,
    bool IsSuperAdmin,
    bool CanManageInventory,
    bool CanConfigureDiscounts,
    bool CanManageEmployees,
    bool IsActive,
    DateTime CreatedAt);
