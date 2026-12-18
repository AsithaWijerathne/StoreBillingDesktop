using System;
using CommunityToolkit.Mvvm.ComponentModel;
using StoreBilling.Application.DTOs;

namespace StoreBillingDesktop.Features.Employees;

/// <summary>
/// Editable UI row for a single employee's permissions and active status.
/// </summary>
public sealed partial class EmployeeItemViewModel : ObservableObject
{
    public int Id { get; }
    public string FullName { get; }
    public string EmployeeCode { get; }
    public bool IsSuperAdmin { get; }
    public DateTime CreatedAt { get; }

    [ObservableProperty] private bool _canManageInventory;
    [ObservableProperty] private bool _canConfigureDiscounts;
    [ObservableProperty] private bool _canManageEmployees;
    [ObservableProperty] private bool _isActive;

    public string RoleLabel => IsSuperAdmin ? "Super Admin" : "Staff";

    public EmployeeItemViewModel(EmployeeDto dto)
    {
        Id = dto.Id;
        FullName = dto.FullName;
        EmployeeCode = dto.EmployeeCode;
        IsSuperAdmin = dto.IsSuperAdmin;
        CreatedAt = dto.CreatedAt;
        _canManageInventory = dto.CanManageInventory;
        _canConfigureDiscounts = dto.CanConfigureDiscounts;
        _canManageEmployees = dto.CanManageEmployees;
        _isActive = dto.IsActive;
    }
}
