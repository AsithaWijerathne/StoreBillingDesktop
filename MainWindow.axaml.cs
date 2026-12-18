using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using StoreBillingDesktop.Features.Shell;

namespace StoreBillingDesktop;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    public MainWindow(MainShellViewModel vm)
    {
        InitializeComponent();
        DataContext = vm;
        vm.PropertyChanged += Shell_PropertyChanged;
        vm.Billing.PropertyChanged += Billing_PropertyChanged;
        vm.Inventory.PropertyChanged += Inventory_PropertyChanged;
        AddHandler(KeyDownEvent, MainWindow_KeyDown, RoutingStrategies.Tunnel);

        Opened += (_, _) => FocusTextBox("LoginPinInput", selectAll: false);
    }

    private void FocusTextBox(string name, bool selectAll = true)
    {
        Dispatcher.UIThread.Post(() =>
        {
            var box = this.FindControl<TextBox>(name);
            box?.Focus();
            if (selectAll) box?.SelectAll();
        });
    }

    private void FocusControl<T>(string name) where T : Control
    {
        Dispatcher.UIThread.Post(() => this.FindControl<T>(name)?.Focus());
    }

    private void Shell_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (DataContext is not MainShellViewModel vm) return;

        switch (e.PropertyName)
        {
            case nameof(MainShellViewModel.IsInventoryViewOpen):
                if (vm.IsInventoryViewOpen && !vm.Inventory.IsFormOpen)
                {
                    Dispatcher.UIThread.Post(() => this.FindControl<Views.InventoryView>("InventoryViewControl")?.FocusBarcode());
                }
                break;

            case nameof(MainShellViewModel.IsLoggedIn):
                if (vm.IsLoggedIn)
                {
                    RefocusScannerIfHome(vm);
                }
                else
                {
                    FocusTextBox("LoginPinInput", selectAll: false);
                }
                break;
        }
    }

    private void Billing_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (DataContext is not MainShellViewModel vm) return;

        switch (e.PropertyName)
        {
            case nameof(vm.Billing.IsQuantityPromptOpen):
                if (vm.Billing.IsQuantityPromptOpen) FocusTextBox("QuantityPromptInput");
                else RefocusScannerIfHome(vm);
                break;

            case nameof(vm.Billing.IsPaymentOpen):
                if (vm.Billing.IsPaymentOpen) FocusTextBox("PaymentTenderedInput");
                else if (!vm.Billing.IsReceiptOpen) RefocusScannerIfHome(vm);
                break;

            case nameof(vm.Billing.IsBatchSelectOpen):
                if (vm.Billing.IsBatchSelectOpen) FocusControl<ListBox>("BatchSelectList");
                else RefocusScannerIfHome(vm);
                break;

            case nameof(vm.Billing.IsReceiptOpen):
            case nameof(vm.Billing.IsSuspendedBillsOpen):
            case nameof(vm.Billing.IsAlertsOpen):
                RefocusScannerIfHome(vm);
                break;
        }
    }

    private void Inventory_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (DataContext is not MainShellViewModel vm) return;

        if (e.PropertyName == nameof(vm.Inventory.IsFormOpen))
        {
            if (vm.Inventory.IsFormOpen) FocusTextBox("FormBarcodeInput");
            else RefocusScannerIfHome(vm);
        }
    }

    private void RefocusScannerIfHome(MainShellViewModel vm)
    {
        if (!vm.IsLoggedIn || !vm.IsHomeViewOpen) return;
        if (vm.Billing.IsBatchSelectOpen || vm.Billing.IsQuantityPromptOpen || vm.Billing.IsPaymentOpen ||
            vm.Billing.IsReceiptOpen || vm.Billing.IsSuspendedBillsOpen || vm.Billing.IsAlertsOpen ||
            vm.Inventory.IsFormOpen)
        {
            return;
        }

        Dispatcher.UIThread.Post(() => this.FindControl<Views.HomeView>("HomeViewControl")?.FocusScanner());
    }

    private void MainWindow_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled || DataContext is not MainShellViewModel vm) return;

        if (!vm.IsLoggedIn)
        {
            if (e.Key == Key.Escape)
            {
                vm.Auth.ClearPin();
                this.FindControl<TextBox>("LoginPinInput")?.Focus();
                e.Handled = true;
            }
            return;
        }

        if (e.Key == Key.Escape)
        {
            if (vm.Billing.CloseTopModal())
            {
                e.Handled = true;
                RefocusScannerIfHome(vm);
            }
            return;
        }

        bool ctrl = e.KeyModifiers.HasFlag(KeyModifiers.Control);
        bool alt = e.KeyModifiers.HasFlag(KeyModifiers.Alt);

        if (vm.Billing.IsBatchSelectOpen)
        {
            if (e.Key == Key.Up) { vm.Billing.MoveBatchSelection(-1); e.Handled = true; }
            else if (e.Key == Key.Down) { vm.Billing.MoveBatchSelection(1); e.Handled = true; }
            else if (e.Key == Key.Enter) { vm.Billing.ConfirmSelectedBatch(); e.Handled = true; }
            return;
        }

        if (vm.Billing.IsQuantityPromptOpen)
        {
            if (e.Key == Key.F2 || (ctrl && e.Key == Key.U)) { vm.Billing.CycleUnit(); e.Handled = true; }
            else if (alt && (e.Key == Key.D1 || e.Key == Key.NumPad1)) { vm.Billing.SelectUnitIndex(0); e.Handled = true; }
            else if (alt && (e.Key == Key.D2 || e.Key == Key.NumPad2)) { vm.Billing.SelectUnitIndex(1); e.Handled = true; }
            return;
        }

        if (vm.Billing.IsReceiptOpen)
        {
            if (e.Key == Key.Enter) { vm.Billing.CloseReceipt(); e.Handled = true; }
            return;
        }

        if (vm.Inventory.IsFormOpen)
        {
            if (e.Key == Key.F2 || (ctrl && e.Key == Key.U)) { vm.Inventory.CycleInventoryUnit(); e.Handled = true; }
            else if (alt && (e.Key == Key.D1 || e.Key == Key.NumPad1)) { vm.Inventory.SelectInventoryUnitIndex(0); e.Handled = true; }
            else if (alt && (e.Key == Key.D2 || e.Key == Key.NumPad2)) { vm.Inventory.SelectInventoryUnitIndex(1); e.Handled = true; }
            else if (alt && (e.Key == Key.D3 || e.Key == Key.NumPad3)) { vm.Inventory.SelectInventoryUnitIndex(2); e.Handled = true; }
            else if (ctrl && e.Key == Key.S) { _ = vm.Inventory.SaveProductAsync(); this.FindControl<TextBox>("FormBarcodeInput")?.Focus(); e.Handled = true; }
            return;
        }

        if (vm.Billing.IsBatchSelectOpen || vm.Billing.IsPaymentOpen || vm.Billing.IsSuspendedBillsOpen ||
            vm.Billing.IsAlertsOpen || vm.Settings.IsConfirmClearDBOpen)
        {
            return;
        }

        if (vm.IsInventoryViewOpen)
        {
            if (e.Key == Key.F1) { this.FindControl<Views.InventoryView>("InventoryViewControl")?.FocusBarcode(); e.Handled = true; }
            else if (e.Key == Key.F2 || (ctrl && e.Key == Key.U)) { vm.Inventory.CycleInventoryUnit(); e.Handled = true; }
            else if (alt && (e.Key == Key.D1 || e.Key == Key.NumPad1)) { vm.Inventory.SelectInventoryUnitIndex(0); e.Handled = true; }
            else if (alt && (e.Key == Key.D2 || e.Key == Key.NumPad2)) { vm.Inventory.SelectInventoryUnitIndex(1); e.Handled = true; }
            else if (alt && (e.Key == Key.D3 || e.Key == Key.NumPad3)) { vm.Inventory.SelectInventoryUnitIndex(2); e.Handled = true; }
            else if (ctrl && e.Key == Key.S) { _ = vm.Inventory.SaveProductAsync(); this.FindControl<Views.InventoryView>("InventoryViewControl")?.FocusBarcode(); e.Handled = true; }
            return;
        }

        if (!vm.IsHomeViewOpen) return;

        if (vm.CanManageInventory && ctrl && e.Key == Key.N) { vm.Inventory.OpenNewProductForm(); e.Handled = true; return; }

        if (e.Key == Key.F1) { this.FindControl<Views.HomeView>("HomeViewControl")?.FocusScanner(); e.Handled = true; }
        else if (e.Key == Key.F2 || (ctrl && e.Key == Key.U)) { vm.Billing.CycleUnit(); e.Handled = true; }
        else if (alt && (e.Key == Key.D1 || e.Key == Key.NumPad1)) { vm.Billing.SelectUnitIndex(0); e.Handled = true; }
        else if (alt && (e.Key == Key.D2 || e.Key == Key.NumPad2)) { vm.Billing.SelectUnitIndex(1); e.Handled = true; }
        else if (e.Key == Key.F4) { vm.Billing.SuspendCurrentBill(); e.Handled = true; }
        else if (e.Key == Key.F5) { vm.Billing.OpenSuspendedBills(); e.Handled = true; }
        else if (e.Key == Key.F8) { vm.Billing.OpenAlerts(); e.Handled = true; }
        else if (e.Key == Key.F9) { vm.Billing.OpenPayment(); e.Handled = true; }
        else if (ctrl && e.Key == Key.F) { this.FindControl<Views.HomeView>("HomeViewControl")?.FocusInventorySearch(); e.Handled = true; }
    }

    private void QuantityPromptInput_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DataContext is MainShellViewModel vm)
        {
            _ = vm.Billing.ConfirmQuantityAsync();
            e.Handled = true;
        }
    }

    private void CustomerPhoneInput_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DataContext is MainShellViewModel vm)
        {
            _ = vm.Billing.SearchCustomerAsync();
            e.Handled = true;
        }
    }

    private void PaymentTenderedInput_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DataContext is MainShellViewModel vm)
        {
            _ = vm.Billing.FinalizeSaleAsync();
            e.Handled = true;
        }
    }

    private void BatchItem_Tapped(object? sender, TappedEventArgs e)
    {
        if (DataContext is MainShellViewModel vm && sender is Control { DataContext: Models.Product batch })
        {
            vm.Billing.SelectBatchForCart(batch);
            e.Handled = true;
        }
    }

    private void FormBarcodeInput_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || DataContext is not MainShellViewModel vm) return;

        if (string.IsNullOrWhiteSpace(vm.Inventory.NewName))
        {
            this.FindControl<TextBox>("FormNameInput")?.Focus();
        }
        else
        {
            FocusTextBox("FormQuantityInput");
        }
        e.Handled = true;
    }

    private void FormNameInput_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        FocusTextBox("FormQuantityInput");
        e.Handled = true;
    }

    private void FormQuantityInput_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || DataContext is not MainShellViewModel vm) return;

        if (string.IsNullOrWhiteSpace(vm.Inventory.NewPrice))
        {
            FocusTextBox("FormPriceInput");
        }
        else
        {
            _ = vm.Inventory.SaveProductAsync();
            FocusTextBox("FormBarcodeInput");
        }
        e.Handled = true;
    }

    private void FormPriceInput_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || DataContext is not MainShellViewModel vm) return;
        _ = vm.Inventory.SaveProductAsync();
        FocusTextBox("FormBarcodeInput");
        e.Handled = true;
    }

    private void LoginPinInput_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DataContext is MainShellViewModel vm)
        {
            _ = vm.Auth.LoginAsync();
            e.Handled = true;
        }
    }
}
