using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StoreBillingDesktop.Features.Auth;
using StoreBillingDesktop.Features.Billing;
using StoreBillingDesktop.Features.Employees;
using StoreBillingDesktop.Features.Inventory;
using StoreBillingDesktop.Features.Reports;
using StoreBillingDesktop.Features.Settings;
using StoreBillingDesktop.Shared.Services;

namespace StoreBillingDesktop.Features.Shell;

/// <summary>
/// Lean desktop shell ViewModel coordinating authentication, role permissions, navigation, and Feature slices.
/// </summary>
public sealed partial class MainShellViewModel : ViewModelBase
{
    public LoginViewModel Auth { get; }
    public BillingViewModel Billing { get; }
    public InventoryViewModel Inventory { get; }
    public EmployeesViewModel Employees { get; }
    public ReportsViewModel Reports { get; }
    public SettingsViewModel Settings { get; }

    [ObservableProperty] private bool _isLoggedIn;
    [ObservableProperty] private bool _isAdmin;
    [ObservableProperty] private bool _isSuperAdmin;
    [ObservableProperty] private bool _canManageInventory;
    [ObservableProperty] private bool _canManageEmployees;
    [ObservableProperty] private string _currentEmployeeName = string.Empty;

    [ObservableProperty] private bool _isHomeViewOpen = true;
    [ObservableProperty] private bool _isInventoryViewOpen;
    [ObservableProperty] private bool _isEmployeesViewOpen;
    [ObservableProperty] private bool _isReportsViewOpen;
    [ObservableProperty] private bool _isSettingsViewOpen;

    [ObservableProperty] private string _homeNavColor = "#374151";
    [ObservableProperty] private string _inventoryNavColor = "Transparent";
    [ObservableProperty] private string _employeesNavColor = "Transparent";
    [ObservableProperty] private string _reportsNavColor = "Transparent";
    [ObservableProperty] private string _settingsNavColor = "Transparent";

    public MainShellViewModel(
        LoginViewModel auth,
        BillingViewModel billing,
        InventoryViewModel inventory,
        EmployeesViewModel employees,
        ReportsViewModel reports,
        SettingsViewModel settings)
    {
        Auth = auth;
        Billing = billing;
        Inventory = inventory;
        Employees = employees;
        Reports = reports;
        Settings = settings;

        Auth.Authenticated += authResult =>
        {
            IsAdmin = authResult.IsAdmin;
            IsSuperAdmin = authResult.IsSuperAdmin;
            CanManageInventory = authResult.CanManageInventory;
            CanManageEmployees = authResult.CanManageEmployees;
            CurrentEmployeeName = authResult.EmployeeName;

            Billing.IsAdmin = authResult.IsAdmin;
            Billing.CanManageInventory = authResult.CanManageInventory;
            Billing.CanConfigureDiscounts = authResult.CanConfigureDiscounts;
            Billing.CurrentEmployeeId = authResult.EmployeeId;
            Billing.CurrentEmployeeName = authResult.EmployeeName;

            IsLoggedIn = true;
            Navigate("Home");
        };

        Settings.DatabaseChanged += () =>
        {
            _ = Billing.RefreshInventoryAsync();
            _ = Inventory.RefreshAsync();
            _ = Employees.RefreshAsync();
            _ = Reports.RefreshAsync();
        };
    }

    [RelayCommand]
    public void Navigate(string viewName)
    {
        IsHomeViewOpen = viewName == "Home";
        IsInventoryViewOpen = viewName == "Inventory";
        IsEmployeesViewOpen = viewName == "Employees";
        IsReportsViewOpen = viewName == "Reports";
        IsSettingsViewOpen = viewName == "Settings";

        HomeNavColor = IsHomeViewOpen ? "#374151" : "Transparent";
        InventoryNavColor = IsInventoryViewOpen ? "#374151" : "Transparent";
        EmployeesNavColor = IsEmployeesViewOpen ? "#374151" : "Transparent";
        ReportsNavColor = IsReportsViewOpen ? "#374151" : "Transparent";
        SettingsNavColor = IsSettingsViewOpen ? "#374151" : "Transparent";

        if (IsHomeViewOpen) _ = Billing.RefreshInventoryAsync();
        else if (IsInventoryViewOpen) _ = Inventory.RefreshAsync();
        else if (IsEmployeesViewOpen) _ = Employees.RefreshAsync();
        else if (IsReportsViewOpen) _ = Reports.RefreshAsync();
    }

    [RelayCommand]
    public void Logout()
    {
        IsLoggedIn = false;
        IsAdmin = false;
        IsSuperAdmin = false;
        CanManageInventory = false;
        CanManageEmployees = false;
        CurrentEmployeeName = string.Empty;
        Billing.ClearOnLogout();
        Auth.Message = "Enter your 8-digit Employee ID to access the terminal.";
        Auth.ClearPin();
        Navigate("Home");
    }

    [RelayCommand]
    public void ExitApplication() => Settings.ExitApplication();
}
