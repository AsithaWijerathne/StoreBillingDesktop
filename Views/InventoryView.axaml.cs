using Avalonia.Controls;
using Avalonia.Input;
using StoreBillingDesktop.ViewModels;

namespace StoreBillingDesktop.Views;

public partial class InventoryView : UserControl
{
    public InventoryView()
    {
        InitializeComponent();
    }

    public void FocusBarcode()
    {
        InvBarcodeInput?.Focus();
        InvBarcodeInput?.SelectAll();
    }

    private void InvBarcodeInput_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || DataContext is not MainViewModel vm) return;

        if (string.IsNullOrWhiteSpace(vm.NewName))
        {
            InvNameInput?.Focus();
        }
        else
        {
            InvQuantityInput?.Focus();
            InvQuantityInput?.SelectAll();
        }
        e.Handled = true;
    }

    private void InvNameInput_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        InvQuantityInput?.Focus();
        InvQuantityInput?.SelectAll();
        e.Handled = true;
    }

    private void InvQuantityInput_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || DataContext is not MainViewModel vm) return;

        if (string.IsNullOrWhiteSpace(vm.NewPrice))
        {
            InvPriceInput?.Focus();
            InvPriceInput?.SelectAll();
        }
        else
        {
            vm.SaveProduct();
            InvBarcodeInput?.Focus();
        }
        e.Handled = true;
    }

    private void InvPriceInput_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || DataContext is not MainViewModel vm) return;
        vm.SaveProduct();
        InvBarcodeInput?.Focus();
        e.Handled = true;
    }
}