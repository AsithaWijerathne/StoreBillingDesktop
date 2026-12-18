namespace StoreBilling.Application.DTOs;

/// <summary>
/// Response payload for employee PIN/ID authentication including granted feature permissions.
/// </summary>
public sealed record AuthResultDto(
    bool IsAuthenticated,
    bool IsAdmin,
    int? EmployeeId = null,
    string EmployeeName = "",
    bool IsSuperAdmin = false,
    bool CanManageInventory = false,
    bool CanConfigureDiscounts = false,
    bool CanManageEmployees = false);
