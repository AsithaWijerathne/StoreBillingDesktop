namespace StoreBilling.Application.DTOs;

/// <summary>
/// Request payload for hiring/creating a new employee with an auto-generated 8-digit ID.
/// </summary>
public sealed record CreateEmployeeRequestDto(
    string FullName,
    bool CanManageInventory,
    bool CanConfigureDiscounts,
    bool CanManageEmployees);
