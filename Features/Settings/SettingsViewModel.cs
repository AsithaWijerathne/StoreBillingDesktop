using System;
using System.IO;
using System.Text.Json;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using StoreBilling.Application.Abstractions;
using StoreBillingDesktop.Data;
using StoreBillingDesktop.Shared.Services;

namespace StoreBillingDesktop.Features.Settings;

/// <summary>
/// Feature ViewModel for terminal settings, theme, and database maintenance.
/// </summary>
public sealed partial class SettingsViewModel : ViewModelBase
{
    private const string SettingsFileName = "settings.json";
    private readonly IDbContextFactory<AppDbContext> _dbFactory;
    private readonly IAppPaths _appPaths;
    private bool _isLoading;

    public string[] ThemeOptions { get; } = ["System Default", "Light", "Dark"];

    [ObservableProperty]
    private bool _isLoyaltyEnabled = true;

    [ObservableProperty]
    private bool _isDiscountEnabled = true;

    [ObservableProperty]
    private bool _isTaxEnabled = true;

    [ObservableProperty]
    private string _selectedTheme = "System Default";

    [ObservableProperty]
    private bool _isConfirmClearDBOpen;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    public event Action? DatabaseChanged;

    public SettingsViewModel(IDbContextFactory<AppDbContext> dbFactory, IAppPaths appPaths)
    {
        _dbFactory = dbFactory;
        _appPaths = appPaths;
        Load();
    }

    partial void OnIsLoyaltyEnabledChanged(bool value) { if (!_isLoading) Save(); }
    partial void OnIsDiscountEnabledChanged(bool value) { if (!_isLoading) Save(); }
    partial void OnIsTaxEnabledChanged(bool value) { if (!_isLoading) Save(); }

    partial void OnSelectedThemeChanged(string value)
    {
        ApplyTheme(value);
        if (!_isLoading) Save();
    }

    [RelayCommand]
    public void BackupDatabase()
    {
        try
        {
            var backupDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                "POS_Backups");
            Directory.CreateDirectory(backupDir);

            var destPath = Path.Combine(backupDir, $"store_backup_{DateTime.Now:yyyy-MM-dd_HHmmss}.db");
            SqliteConnection.ClearAllPools();

            if (!File.Exists(_appPaths.DatabasePath))
            {
                StatusMessage = "⚠️ Database file not found.";
                return;
            }

            File.Copy(_appPaths.DatabasePath, destPath, overwrite: true);
            StatusMessage = $"✅ Database backed up to Desktop/POS_Backups/{Path.GetFileName(destPath)}";
        }
        catch (Exception ex)
        {
            StatusMessage = $"❌ Backup failed: {ex.Message}";
        }
    }

    public void RestoreDatabaseFromFile(string backupFilePath)
    {
        try
        {
            if (!File.Exists(backupFilePath))
            {
                StatusMessage = "❌ Backup file not found!";
                return;
            }

            SqliteConnection.ClearAllPools();
            File.Copy(backupFilePath, _appPaths.DatabasePath, overwrite: true);

            using var db = _dbFactory.CreateDbContext();
            db.Database.Migrate();

            StatusMessage = "✅ Database restored successfully from backup!";
            DatabaseChanged?.Invoke();
        }
        catch (Exception ex)
        {
            StatusMessage = $"❌ Restore failed: {ex.Message}";
        }
    }

    [RelayCommand]
    public void OpenClearDbPrompt() => IsConfirmClearDBOpen = true;

    [RelayCommand]
    public void CancelClearDbPrompt() => IsConfirmClearDBOpen = false;

    [RelayCommand]
    public void ConfirmClearDatabase()
    {
        try
        {
            using var db = _dbFactory.CreateDbContext();
            db.OrderItems.RemoveRange(db.OrderItems);
            db.Orders.RemoveRange(db.Orders);
            db.Products.RemoveRange(db.Products);
            db.Customers.RemoveRange(db.Customers);
            db.SaveChanges();

            if (File.Exists("parked_bills.json"))
            {
                File.Delete("parked_bills.json");
            }

            IsConfirmClearDBOpen = false;
            StatusMessage = "🗑️ All database records have been cleared.";
            DatabaseChanged?.Invoke();
        }
        catch (Exception ex)
        {
            StatusMessage = $"❌ Clear database failed: {ex.Message}";
        }
    }

    [RelayCommand]
    public void ExitApplication()
    {
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.Shutdown();
        }
        else
        {
            Environment.Exit(0);
        }
    }

    private void Load()
    {
        if (!File.Exists(SettingsFileName)) return;

        try
        {
            var data = JsonSerializer.Deserialize<SettingsSnapshot>(File.ReadAllText(SettingsFileName));
            if (data is null) return;

            _isLoading = true;
            IsLoyaltyEnabled = data.Loyalty;
            IsDiscountEnabled = data.Discount;
            IsTaxEnabled = data.Tax;
            SelectedTheme = string.IsNullOrWhiteSpace(data.Theme) ? "System Default" : data.Theme;
        }
        catch
        {
            // Keep defaults if settings file is corrupted
        }
        finally
        {
            _isLoading = false;
        }
    }

    private void Save()
    {
        var snapshot = new SettingsSnapshot
        {
            Loyalty = IsLoyaltyEnabled,
            Discount = IsDiscountEnabled,
            Tax = IsTaxEnabled,
            Theme = SelectedTheme
        };

        File.WriteAllText(SettingsFileName, JsonSerializer.Serialize(snapshot));
    }

    private static void ApplyTheme(string themeName)
    {
        if (Application.Current is null) return;

        Application.Current.RequestedThemeVariant = themeName switch
        {
            "Light" => ThemeVariant.Light,
            "Dark" => ThemeVariant.Dark,
            _ => ThemeVariant.Default
        };
    }

    private sealed class SettingsSnapshot
    {
        public bool Loyalty { get; set; } = true;
        public bool Discount { get; set; } = true;
        public bool Tax { get; set; } = true;
        public string Theme { get; set; } = "System Default";
    }
}
