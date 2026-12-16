using Avalonia.Controls;
using Avalonia.Input; // Required for keyboard events
using StoreBillingDesktop.ViewModels; // Required to talk to the Brain

namespace StoreBillingDesktop.Views;

public partial class HomeView : UserControl
{
    public HomeView()
    {
        InitializeComponent();
    }

    public void FocusScanner()
    {
        var scanner = this.FindControl<TextBox>("BarcodeScannerInput");
        scanner?.Focus();
        scanner?.SelectAll();
    }

    public void FocusInventorySearch()
    {
        var searchBox = this.FindControl<TextBox>("InventorySearchInput");
        searchBox?.Focus();
        searchBox?.SelectAll();
    }

    private void BarcodeScannerInput_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            if (sender is TextBox textBox && !string.IsNullOrWhiteSpace(textBox.Text))
            {
                var viewModel = (MainViewModel)DataContext!;
                viewModel.ProcessBarcode(textBox.Text.Trim());
                textBox.Text = ""; // Clear the scanner input
                e.Handled = true;
            }
        }
    }
}