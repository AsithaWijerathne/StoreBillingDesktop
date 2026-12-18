using Avalonia.Controls;
using Avalonia.Input;
using StoreBillingDesktop.Features.Inventory;

namespace StoreBillingDesktop.Views;

public partial class InventoryView : UserControl
{
    public InventoryView()
    {
        InitializeComponent();
    }

    public void FocusBarcode()
    {
        var box = this.FindControl<TextBox>("InvBarcodeInput");
        box?.Focus();
        box?.SelectAll();
    }

    private void FocusBox(string name, bool selectAll = true)
    {
        var box = this.FindControl<TextBox>(name);
        box?.Focus();
        if (selectAll) box?.SelectAll();
    }

    private void InvBarcodeInput_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || DataContext is not InventoryViewModel vm) return;

        if (string.IsNullOrWhiteSpace(vm.NewName))
        {
            FocusBox("InvNameInput", selectAll: false);
        }
        else
        {
            FocusBox("InvQuantityInput");
        }
        e.Handled = true;
    }

    private void InvNameInput_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        FocusBox("InvQuantityInput");
        e.Handled = true;
    }

    private void InvQuantityInput_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || DataContext is not InventoryViewModel vm) return;

        if (string.IsNullOrWhiteSpace(vm.NewPrice))
        {
            FocusBox("InvPriceInput");
        }
        else
        {
            _ = vm.SaveProductAsync();
            FocusBox("InvBarcodeInput", selectAll: false);
        }
        e.Handled = true;
    }

    private void InvPriceInput_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || DataContext is not InventoryViewModel vm) return;
        _ = vm.SaveProductAsync();
        FocusBox("InvBarcodeInput", selectAll: false);
        e.Handled = true;
    }
}