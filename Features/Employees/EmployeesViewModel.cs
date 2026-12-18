using System.Collections.ObjectModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StoreBilling.Application.Abstractions;
using StoreBilling.Application.DTOs;
using StoreBilling.Application.UseCases.Employees;
using StoreBillingDesktop.Shared.Services;

namespace StoreBillingDesktop.Features.Employees;

/// <summary>
/// Feature ViewModel for hiring employees, generating 8-digit login IDs, and managing permissions.
/// </summary>
public sealed partial class EmployeesViewModel(
    IEmployeeRepository employeeRepository,
    CreateEmployeeUseCase createEmployee,
    UpdateEmployeePermissionsUseCase updatePermissions) : ViewModelBase
{
    public ObservableCollection<EmployeeItemViewModel> Employees { get; } = new();

    [ObservableProperty] private string _newFullName = string.Empty;
    [ObservableProperty] private bool _newCanManageInventory;
    [ObservableProperty] private bool _newCanConfigureDiscounts;
    [ObservableProperty] private bool _newCanManageEmployees;

    [ObservableProperty] private string _statusMessage = string.Empty;
    [ObservableProperty] private string _lastGeneratedCodeBanner = string.Empty;
    [ObservableProperty] private bool _hasGeneratedCodeBanner;

    [RelayCommand]
    public async Task RefreshAsync()
    {
        var list = await employeeRepository.GetAllAsync();
        Employees.Clear();
        foreach (var dto in list)
        {
            Employees.Add(new EmployeeItemViewModel(dto));
        }
    }

    [RelayCommand]
    public async Task CreateEmployeeAsync()
    {
        HasGeneratedCodeBanner = false;
        var result = await createEmployee.ExecuteAsync(new CreateEmployeeRequestDto(
            NewFullName,
            NewCanManageInventory,
            NewCanConfigureDiscounts,
            NewCanManageEmployees));

        if (result.IsFailure)
        {
            StatusMessage = $"⚠️ {result.Error.Message}";
            return;
        }

        var created = result.Value;
        LastGeneratedCodeBanner = $"🎉 Created {created.FullName} — Unique 8-Digit Login ID: {created.EmployeeCode}";
        HasGeneratedCodeBanner = true;
        StatusMessage = "✅ Employee added. Share the 8-digit ID with them to log in.";

        NewFullName = string.Empty;
        NewCanManageInventory = false;
        NewCanConfigureDiscounts = false;
        NewCanManageEmployees = false;

        await RefreshAsync();
    }

    [RelayCommand]
    public async Task SavePermissionsAsync(EmployeeItemViewModel? item)
    {
        if (item is null) return;

        var result = await updatePermissions.ExecuteAsync(new UpdateEmployeePermissionsRequestDto(
            item.Id,
            item.CanManageInventory,
            item.CanConfigureDiscounts,
            item.CanManageEmployees,
            item.IsActive));

        if (result.IsFailure)
        {
            StatusMessage = $"⚠️ {result.Error.Message}";
            await RefreshAsync();
            return;
        }

        StatusMessage = $"✅ Updated permissions for {item.FullName}.";
    }
}
