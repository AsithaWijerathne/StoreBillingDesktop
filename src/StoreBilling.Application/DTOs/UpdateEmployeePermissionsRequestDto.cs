namespace StoreBilling.Application.DTOs;

/// <summary>
/// Request payload for updating an employee's permissions and active status.
/// </summary>
public sealed record UpdateEmployeePermissionsRequestDto(
    int EmployeeId,
    bool CanManageInventory,
    bool CanConfigureDiscounts,
    bool CanManageEmployees,
    bool IsActive);
