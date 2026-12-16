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

        Opened += (_, _) => Dispatcher.UIThread.Post(() => LoginPinInput?.Focus());
    }

    private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (DataContext is not MainViewModel vm) return;

        switch (e.PropertyName)
        {
            case nameof(MainViewModel.IsQuantityPromptOpen):
                if (vm.IsQuantityPromptOpen)
                {
                    Dispatcher.UIThread.Post(() =>
                    {
                        QuantityPromptInput?.Focus();
                        QuantityPromptInput?.SelectAll();
                    });
                }
                else
                {
                    RefocusScannerIfHome(vm);
                }
                break;

            case nameof(MainViewModel.IsPaymentOpen):
                if (vm.IsPaymentOpen)
                {
                    Dispatcher.UIThread.Post(() =>
                    {
                        PaymentTenderedInput?.Focus();
                        PaymentTenderedInput?.SelectAll();
                    });
                }
                else if (!vm.IsReceiptOpen)
                {
                    RefocusScannerIfHome(vm);
                }
                break;

            case nameof(MainViewModel.IsBatchSelectOpen):
                if (vm.IsBatchSelectOpen)
                {
                    Dispatcher.UIThread.Post(() => BatchSelectList?.Focus());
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
                    Dispatcher.UIThread.Post(() =>
                    {
                        FormBarcodeInput?.Focus();
                        FormBarcodeInput?.SelectAll();
                    });
                }
                else
                {
                    RefocusScannerIfHome(vm);
                }
                break;

            case nameof(MainViewModel.IsInventoryViewOpen):
                if (vm.IsInventoryViewOpen && !vm.IsFormOpen)
                {
                    Dispatcher.UIThread.Post(() => InventoryViewControl?.FocusBarcode());
                }
                break;

            case nameof(MainViewModel.IsLoggedIn):
                if (vm.IsLoggedIn)
                {
                    RefocusScannerIfHome(vm);
                }
                else
                {
                    Dispatcher.UIThread.Post(() => LoginPinInput?.Focus());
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

        Dispatcher.UIThread.Post(() => HomeViewControl?.FocusScanner());
    }

    private void MainWindow_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled || DataContext is not MainViewModel vm) return;

        if (!vm.IsLoggedIn)
        {
            if (e.Key == Key.Escape)
            {
                vm.LoginPin = "";
                LoginPinInput?.Focus();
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
                FormBarcodeInput?.Focus();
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
                InventoryViewControl?.FocusBarcode();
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
                InventoryViewControl?.FocusBarcode();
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
            HomeViewControl?.FocusScanner();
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
            HomeViewControl?.FocusInventorySearch();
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
            FormNameInput?.Focus();
        }
        else
        {
            FormQuantityInput?.Focus();
            FormQuantityInput?.SelectAll();
        }
        e.Handled = true;
    }

    private void FormNameInput_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        FormQuantityInput?.Focus();
        FormQuantityInput?.SelectAll();
        e.Handled = true;
    }

    private void FormQuantityInput_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || DataContext is not MainViewModel vm) return;

        if (string.IsNullOrWhiteSpace(vm.NewPrice))
        {
            FormPriceInput?.Focus();
            FormPriceInput?.SelectAll();
        }
        else
        {
            vm.SaveProduct();
            FormBarcodeInput?.Focus();
        }
        e.Handled = true;
    }

    private void FormPriceInput_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || DataContext is not MainViewModel vm) return;
        vm.SaveProduct();
        FormBarcodeInput?.Focus();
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