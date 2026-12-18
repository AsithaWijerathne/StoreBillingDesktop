using System;
using System.IO;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using StoreBillingDesktop.Features.Settings;

namespace StoreBillingDesktop.Views;

public partial class SettingsView : UserControl
{
    public SettingsView()
    {
        InitializeComponent();
    }

    private async void OnRestoreBackupClicked(object? sender, RoutedEventArgs e)
    {
        // 1. Get the top-level window to access Avalonia's StorageProvider
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel == null) return;

        // 2. Try to start the file picker directly inside Desktop/POS_Backups
        string backupFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Desktop), 
            "POS_Backups");

        IStorageFolder? startLocation = null;
        if (Directory.Exists(backupFolder))
        {
            startLocation = await topLevel.StorageProvider.TryGetFolderFromPathAsync(backupFolder);
        }

        // 3. Open the native Windows file picker filtered to .db files
        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Select POS Database Backup (.db)",
            AllowMultiple = false,
            SuggestedStartLocation = startLocation,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("SQLite Database Files")
                {
                    Patterns = new[] { "*.db", "*.sqlite", "*.sqlite3" }
                }
            }
        });

        // 4. Pass the chosen file path to SettingsViewModel
        if (files.Count >= 1)
        {
            string selectedFilePath = files[0].Path.LocalPath;
            if (DataContext is SettingsViewModel vm)
            {
                vm.RestoreDatabaseFromFile(selectedFilePath);
            }
        }
    }
}