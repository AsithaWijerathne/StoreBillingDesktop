using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using StoreBillingDesktop.ViewModels;

namespace StoreBillingDesktop;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        var vm = new MainViewModel();
        DataContext = vm;
        vm.PropertyChanged += ViewModel_PropertyChanged;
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

    private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (DataContext is not MainViewModel vm) return;

        switch (e.PropertyName)
        {
            case nameof(MainViewModel.IsQuantityPromptOpen):
                if (vm.IsQuantityPromptOpen)
                {
                    FocusTextBox("QuantityPromptInput");
                }
                else
                {
                    RefocusScannerIfHome(vm);
                }
                break;

            case nameof(MainViewModel.IsPaymentOpen):
                if (vm.IsPaymentOpen)
                {
                    FocusTextBox("PaymentTenderedInput");
                }
                else if (!vm.IsReceiptOpen)
                {
                    RefocusScannerIfHome(vm);
                }
                break;

            case nameof(MainViewModel.IsBatchSelectOpen):
                if (vm.IsBatchSelectOpen)
                {
                    FocusControl<ListBox>("BatchSelectList");
                }
                else
                {
                    RefocusScannerIfHome(vm);
                }
                break;

            case nameof(MainViewModel.IsReceiptOpen):
            case nameof(MainViewModel.IsSuspendedBillsOpen):
            case nameof(MainViewModel.IsAlertsOpen):
                RefocusScannerIfHome(vm);
                break;

            case nameof(MainViewModel.IsFormOpen):
                if (vm.IsFormOpen)
                {
                    FocusTextBox("FormBarcodeInput");
                }
                else
                {
                    RefocusScannerIfHome(vm);
                }
                break;

            case nameof(MainViewModel.IsInventoryViewOpen):
                if (vm.IsInventoryViewOpen && !vm.IsFormOpen)
                {
                    Dispatcher.UIThread.Post(() => this.FindControl<Views.InventoryView>("InventoryViewControl")?.FocusBarcode());
                }
                break;

            case nameof(MainViewModel.IsLoggedIn):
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

    private void RefocusScannerIfHome(MainViewModel vm)
    {
        if (!vm.IsLoggedIn || !vm.IsHomeViewOpen) return;
        if (vm.IsBatchSelectOpen || vm.IsQuantityPromptOpen || vm.IsPaymentOpen ||
            vm.IsReceiptOpen || vm.IsSuspendedBillsOpen || vm.IsAlertsOpen || vm.IsFormOpen)
        {
            return;
        }

        Dispatcher.UIThread.Post(() => this.FindControl<Views.HomeView>("HomeViewControl")?.FocusScanner());
    }

    private void MainWindow_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled || DataContext is not MainViewModel vm) return;

        if (!vm.IsLoggedIn)
        {
            if (e.Key == Key.Escape)
            {
                vm.LoginPin = "";
                this.FindControl<TextBox>("LoginPinInput")?.Focus();
                e.Handled = true;
            }
            return;
        }

        if (e.Key == Key.Escape)
        {
            if (vm.CloseTopModal())
            {
                e.Handled = true;
                RefocusScannerIfHome(vm);
            }
            return;
        }

        bool ctrl = e.KeyModifiers.HasFlag(KeyModifiers.Control);
        bool alt = e.KeyModifiers.HasFlag(KeyModifiers.Alt);

        // Modal-specific shortcuts
        if (vm.IsBatchSelectOpen)
        {
            if (e.Key == Key.Up)
            {
                vm.MoveBatchSelection(-1);
                e.Handled = true;
            }
            else if (e.Key == Key.Down)
            {
                vm.MoveBatchSelection(1);
                e.Handled = true;
            }
            else if (e.Key == Key.Enter)
            {
                vm.ConfirmSelectedBatch();
                e.Handled = true;
            }
            return;
        }

        if (vm.IsQuantityPromptOpen)
        {
            if (e.Key == Key.F2 || (ctrl && e.Key == Key.U))
            {
                vm.CycleUnit();
                e.Handled = true;
            }
            else if (alt && (e.Key == Key.D1 || e.Key == Key.NumPad1))
            {
                vm.SelectUnitIndex(0);
                e.Handled = true;
            }
            else if (alt && (e.Key == Key.D2 || e.Key == Key.NumPad2))
            {
                vm.SelectUnitIndex(1);
                e.Handled = true;
            }
            return;
        }

        if (vm.IsReceiptOpen)
        {
            if (e.Key == Key.Enter)
            {
                vm.CloseReceipt();
                e.Handled = true;
            }
            return;
        }

        if (vm.IsFormOpen)
        {
            if (e.Key == Key.F2 || (ctrl && e.Key == Key.U))
            {
                vm.CycleInventoryUnit();
                e.Handled = true;
            }
            else if (alt && (e.Key == Key.D1 || e.Key == Key.NumPad1))
            {
                vm.SelectInventoryUnitIndex(0);
                e.Handled = true;
            }
            else if (alt && (e.Key == Key.D2 || e.Key == Key.NumPad2))
            {
                vm.SelectInventoryUnitIndex(1);
                e.Handled = true;
            }
            else if (alt && (e.Key == Key.D3 || e.Key == Key.NumPad3))
            {
                vm.SelectInventoryUnitIndex(2);
                e.Handled = true;
            }
            else if (ctrl && e.Key == Key.S)
            {
                vm.SaveProduct();
                this.FindControl<TextBox>("FormBarcodeInput")?.Focus();
                e.Handled = true;
            }
            return;
        }

        // Do not trigger register shortcuts while another modal is open
        if (vm.IsBatchSelectOpen || vm.IsPaymentOpen || vm.IsSuspendedBillsOpen ||
            vm.IsAlertsOpen || vm.IsConfirmClearDBOpen)
        {
            return;
        }

        if (vm.IsInventoryViewOpen)
        {
            if (e.Key == Key.F1)
            {
                this.FindControl<Views.InventoryView>("InventoryViewControl")?.FocusBarcode();
                e.Handled = true;
            }
            else if (e.Key == Key.F2 || (ctrl && e.Key == Key.U))
            {
                vm.CycleInventoryUnit();
                e.Handled = true;
            }
            else if (alt && (e.Key == Key.D1 || e.Key == Key.NumPad1))
            {
                vm.SelectInventoryUnitIndex(0);
                e.Handled = true;
            }
            else if (alt && (e.Key == Key.D2 || e.Key == Key.NumPad2))
            {
                vm.SelectInventoryUnitIndex(1);
                e.Handled = true;
            }
            else if (alt && (e.Key == Key.D3 || e.Key == Key.NumPad3))
            {
                vm.SelectInventoryUnitIndex(2);
                e.Handled = true;
            }
            else if (ctrl && e.Key == Key.S)
            {
                vm.SaveProduct();
                this.FindControl<Views.InventoryView>("InventoryViewControl")?.FocusBarcode();
                e.Handled = true;
            }
            return;
        }

        if (!vm.IsHomeViewOpen) return;

        if (vm.IsAdmin && ctrl && e.Key == Key.N)
        {
            vm.OpenNewProductForm();
            e.Handled = true;
            return;
        }

        // Home/Register shortcuts (safe with TextBox typing)
        if (e.Key == Key.F1)
        {
            this.FindControl<Views.HomeView>("HomeViewControl")?.FocusScanner();
            e.Handled = true;
        }
        else if (e.Key == Key.F2 || (ctrl && e.Key == Key.U))
        {
            vm.CycleUnit();
            e.Handled = true;
        }
        else if (alt && (e.Key == Key.D1 || e.Key == Key.NumPad1))
        {
            vm.SelectUnitIndex(0);
            e.Handled = true;
        }
        else if (alt && (e.Key == Key.D2 || e.Key == Key.NumPad2))
        {
            vm.SelectUnitIndex(1);
            e.Handled = true;
        }
        else if (e.Key == Key.F4)
        {
            vm.SuspendCurrentBill();
            e.Handled = true;
        }
        else if (e.Key == Key.F5)
        {
            vm.OpenSuspendedBills();
            e.Handled = true;
        }
        else if (e.Key == Key.F8)
        {
            vm.OpenAlerts();
            e.Handled = true;
        }
        else if (e.Key == Key.F9)
        {
            vm.OpenPayment();
            e.Handled = true;
        }
        else if (ctrl && e.Key == Key.F)
        {
            this.FindControl<Views.HomeView>("HomeViewControl")?.FocusInventorySearch();
            e.Handled = true;
        }
    }

    private void QuantityPromptInput_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DataContext is MainViewModel vm)
        {
            vm.ConfirmQuantity();
            e.Handled = true;
        }
    }

    private void CustomerPhoneInput_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DataContext is MainViewModel vm)
        {
            vm.SearchCustomer();
            e.Handled = true;
        }
    }

    private void PaymentTenderedInput_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DataContext is MainViewModel vm)
        {
            vm.FinalizeSale();
            e.Handled = true;
        }
    }

    private void BatchItem_Tapped(object? sender, TappedEventArgs e)
    {
        if (DataContext is MainViewModel vm && sender is Control { DataContext: Models.Product batch })
        {
            vm.SelectBatchForCart(batch);
            e.Handled = true;
        }
    }

    private void FormBarcodeInput_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || DataContext is not MainViewModel vm) return;

        if (string.IsNullOrWhiteSpace(vm.NewName))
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
        if (e.Key != Key.Enter || DataContext is not MainViewModel vm) return;

        if (string.IsNullOrWhiteSpace(vm.NewPrice))
        {
            FocusTextBox("FormPriceInput");
        }
        else
        {
            vm.SaveProduct();
            FocusTextBox("FormBarcodeInput");
        }
        e.Handled = true;
    }

    private void FormPriceInput_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || DataContext is not MainViewModel vm) return;
        vm.SaveProduct();
        FocusTextBox("FormBarcodeInput");
        e.Handled = true;
    }

    private void LoginPinInput_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DataContext is MainViewModel vm)
        {
            vm.Login();
            e.Handled = true;
        }
    }
}