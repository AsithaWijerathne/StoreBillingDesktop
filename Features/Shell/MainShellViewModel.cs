using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StoreBillingDesktop.Features.Auth;
using StoreBillingDesktop.Features.Billing;
using StoreBillingDesktop.Features.Inventory;
using StoreBillingDesktop.Features.Reports;
using StoreBillingDesktop.Features.Settings;
using StoreBillingDesktop.Shared.Services;

namespace StoreBillingDesktop.Features.Shell;

/// <summary>
/// Lean desktop shell ViewModel coordinating authentication, navigation, and Feature slices.
/// </summary>
public sealed partial class MainShellViewModel : ViewModelBase
{
    public LoginViewModel Auth { get; }
    public BillingViewModel Billing { get; }
    public InventoryViewModel Inventory { get; }
    public ReportsViewModel Reports { get; }
    public SettingsViewModel Settings { get; }

    [ObservableProperty] private bool _isLoggedIn;
    [ObservableProperty] private bool _isAdmin;

    [ObservableProperty] private bool _isHomeViewOpen = true;
    [ObservableProperty] private bool _isInventoryViewOpen;
    [ObservableProperty] private bool _isReportsViewOpen;
    [ObservableProperty] private bool _isSettingsViewOpen;

    [ObservableProperty] private string _homeNavColor = "#374151";
    [ObservableProperty] private string _inventoryNavColor = "Transparent";
    [ObservableProperty] private string _reportsNavColor = "Transparent";
    [ObservableProperty] private string _settingsNavColor = "Transparent";

    public MainShellViewModel(
        LoginViewModel auth,
        BillingViewModel billing,
        InventoryViewModel inventory,
        ReportsViewModel reports,
        SettingsViewModel settings)
    {
        Auth = auth;
        Billing = billing;
        Inventory = inventory;
        Reports = reports;
        Settings = settings;

        Auth.Authenticated += isAdmin =>
        {
            IsAdmin = isAdmin;
            Billing.IsAdmin = isAdmin;
            IsLoggedIn = true;
            Navigate("Home");
        };

        Settings.DatabaseChanged += () =>
        {
            _ = Billing.RefreshInventoryAsync();
            _ = Inventory.RefreshAsync();
            _ = Reports.RefreshAsync();
        };
    }

    [RelayCommand]
    public void Navigate(string viewName)
    {
        IsHomeViewOpen = viewName == "Home";
        IsInventoryViewOpen = viewName == "Inventory";
        IsReportsViewOpen = viewName == "Reports";
        IsSettingsViewOpen = viewName == "Settings";

        HomeNavColor = IsHomeViewOpen ? "#374151" : "Transparent";
        InventoryNavColor = IsInventoryViewOpen ? "#374151" : "Transparent";
        ReportsNavColor = IsReportsViewOpen ? "#374151" : "Transparent";
        SettingsNavColor = IsSettingsViewOpen ? "#374151" : "Transparent";

        if (IsHomeViewOpen) _ = Billing.RefreshInventoryAsync();
        else if (IsInventoryViewOpen) _ = Inventory.RefreshAsync();
        else if (IsReportsViewOpen) _ = Reports.RefreshAsync();
    }

    [RelayCommand]
    public void Logout()
    {
        IsLoggedIn = false;
        IsAdmin = false;
        Billing.ClearOnLogout();
        Auth.Message = "Enter your secure PIN to access the terminal.";
        Auth.ClearPin();
        Navigate("Home");
    }

    [RelayCommand]
    public void ExitApplication() => Settings.ExitApplication();
}
