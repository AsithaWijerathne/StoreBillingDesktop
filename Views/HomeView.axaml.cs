using Avalonia.Controls;
using Avalonia.Input;
using StoreBillingDesktop.Features.Billing;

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
            if (sender is TextBox textBox && !string.IsNullOrWhiteSpace(textBox.Text) && DataContext is BillingViewModel vm)
            {
                _ = vm.ProcessBarcodeAsync(textBox.Text.Trim());
                textBox.Text = "";
                e.Handled = true;
            }
        }
    }
}