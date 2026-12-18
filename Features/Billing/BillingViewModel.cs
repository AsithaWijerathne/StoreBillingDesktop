using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StoreBilling.Application.Abstractions;
using StoreBilling.Application.DTOs;
using StoreBilling.Application.UseCases.Billing;
using StoreBilling.Application.UseCases.Customers;
using StoreBilling.Domain.Services;
using StoreBilling.Domain.ValueObjects;
using StoreBillingDesktop.Features.Inventory;
using StoreBillingDesktop.Features.Settings;
using StoreBillingDesktop.Models;
using StoreBillingDesktop.Shared.Services;

namespace StoreBillingDesktop.Features.Billing;

/// <summary>
/// Feature ViewModel for the POS register: scanning, cart, batch/quantity prompts, parked bills, alerts, and checkout.
/// </summary>
public sealed partial class BillingViewModel : ViewModelBase
{
    private const string ParkedBillsFile = "parked_bills.json";
    private readonly IProductRepository _productRepository;
    private readonly FindOrCreateCustomerUseCase _findOrCreateCustomer;
    private readonly CheckoutOrderUseCase _checkoutOrder;
    private readonly SettingsViewModel _settings;
    private readonly InventoryViewModel _inventory;

    private List<Product> _allProducts = [];
    private CustomerDto? _currentCustomer;

    public ObservableCollection<CartItem> CurrentBill { get; } = new();
    public ObservableCollection<Product> InventoryList { get; } = new();
    public ObservableCollection<AlertMessage> AlertsList { get; } = new();
    public ObservableCollection<SuspendedCart> SuspendedBills { get; } = new();
    public ObservableCollection<string> PromptAvailableUnits { get; } = new();
    public ObservableCollection<Product> MatchingBatches { get; } = new();

    [ObservableProperty] private bool _isAdmin;
    [ObservableProperty] private bool _canManageInventory;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDiscountInputVisible))]
    private bool _canConfigureDiscounts;
    [ObservableProperty] private int? _currentEmployeeId;
    [ObservableProperty] private string _currentEmployeeName = string.Empty;
    [ObservableProperty] private string _searchQuery = string.Empty;
    [ObservableProperty] private string _scanResultMessage = "Ready for next scan...";
    [ObservableProperty] private CartItem? _selectedCartItem;

    // Totals
    [ObservableProperty] private decimal _subTotal;
    [ObservableProperty] private decimal _discountPercentage;
    [ObservableProperty] private decimal _discountAmount;
    [ObservableProperty] private decimal _taxPercentage;
    [ObservableProperty] private decimal _taxAmount;
    [ObservableProperty] private decimal _billTotal;

    // Settings mirrors
    public bool IsLoyaltyEnabled => _settings.IsLoyaltyEnabled;
    public bool IsDiscountEnabled => _settings.IsDiscountEnabled;
    public bool IsDiscountInputVisible => _settings.IsDiscountEnabled && CanConfigureDiscounts;
    public bool IsTaxEnabled => _settings.IsTaxEnabled;

    // Alerts
    [ObservableProperty] private bool _isAlertsOpen;
    [ObservableProperty] private int _alertCount;
    public bool HasAlerts => AlertCount > 0;
    public string AlertButtonColor => HasAlerts ? "#EF4444" : "#6B7280";

    // Batch selection modal
    [ObservableProperty] private bool _isBatchSelectOpen;
    [ObservableProperty] private Product? _selectedBatch;

    // Quantity prompt modal
    [ObservableProperty] private bool _isQuantityPromptOpen;
    [ObservableProperty] private Product? _promptProduct;
    [ObservableProperty] private string _promptInputQuantity = "1";
    [ObservableProperty] private string _promptSelectedUnit = "Unit";
    [ObservableProperty] private string _promptPreviewText = string.Empty;

    // Suspended bills modal
    [ObservableProperty] private bool _isSuspendedBillsOpen;

    // Payment & receipt modals
    [ObservableProperty] private bool _isPaymentOpen;
    [ObservableProperty] private string _customerPhone = string.Empty;
    [ObservableProperty] private string _customerDetails = "No customer selected.";
    [ObservableProperty] private string _amountTenderedInput = string.Empty;
    [ObservableProperty] private decimal _changeDue;
    [ObservableProperty] private string _paymentMessage = "Enter cash amount...";
    [ObservableProperty] private bool _isReceiptOpen;
    [ObservableProperty] private string _receiptText = string.Empty;

    public BillingViewModel(
        IProductRepository productRepository,
        FindOrCreateCustomerUseCase findOrCreateCustomer,
        CheckoutOrderUseCase checkoutOrder,
        SettingsViewModel settings,
        InventoryViewModel inventory)
    {
        _productRepository = productRepository;
        _findOrCreateCustomer = findOrCreateCustomer;
        _checkoutOrder = checkoutOrder;
        _settings = settings;
        _inventory = inventory;

        _settings.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(SettingsViewModel.IsLoyaltyEnabled))
                OnPropertyChanged(nameof(IsLoyaltyEnabled));
            else if (e.PropertyName is nameof(SettingsViewModel.IsDiscountEnabled))
            {
                OnPropertyChanged(nameof(IsDiscountEnabled));
                OnPropertyChanged(nameof(IsDiscountInputVisible));
                RecalculateTotal();
            }
            else if (e.PropertyName is nameof(SettingsViewModel.IsTaxEnabled))
            {
                OnPropertyChanged(nameof(IsTaxEnabled));
                RecalculateTotal();
            }
        };

        _inventory.InventoryChanged += () => _ = RefreshInventoryAsync();

        LoadParkedBills();
        _ = RefreshInventoryAsync();
    }

    partial void OnSearchQueryChanged(string value) => FilterInventory();
    partial void OnDiscountPercentageChanged(decimal value) => RecalculateTotal();
    partial void OnTaxPercentageChanged(decimal value) => RecalculateTotal();
    partial void OnPromptInputQuantityChanged(string value) => UpdatePromptPreview();
    partial void OnPromptSelectedUnitChanged(string value) => UpdatePromptPreview();

    partial void OnAmountTenderedInputChanged(string value)
    {
        if (decimal.TryParse(value, out var tendered))
        {
            ChangeDue = tendered - BillTotal;
            PaymentMessage = ChangeDue < 0m
                ? "⚠️ Not enough cash!"
                : $"✅ Change Due: Rs. {ChangeDue:N2}";
        }
        else
        {
            ChangeDue = 0m;
            PaymentMessage = "Enter valid amount...";
        }
    }

    public async Task RefreshInventoryAsync()
    {
        var items = await _productRepository.GetAllAsync();
        _allProducts = items.Select(p => new Product
        {
            Id = p.Id,
            Barcode = p.Barcode,
            Name = p.Name,
            Price = p.Price,
            StockQuantity = p.StockQuantity,
            ExpirationDate = p.ExpirationDate,
            BaseUnit = p.BaseUnit
        }).ToList();

        FilterInventory();
        RefreshAlerts();
    }

    private void FilterInventory()
    {
        InventoryList.Clear();
        var q = SearchQuery.Trim();
        var filtered = string.IsNullOrWhiteSpace(q)
            ? _allProducts
            : _allProducts.Where(p =>
                p.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                p.Barcode.Contains(q, StringComparison.OrdinalIgnoreCase));

        foreach (var item in filtered)
        {
            InventoryList.Add(item);
        }
    }

    private void RefreshAlerts()
    {
        AlertsList.Clear();
        foreach (var p in _allProducts)
        {
            if (p.StockQuantity <= 5m)
            {
                AlertsList.Add(new AlertMessage
                {
                    Icon = "📉",
                    Title = $"Low Stock: {p.Name}",
                    Description = $"Only {p.StockQuantity:0.###} {p.BaseUnit} left (Barcode: {p.Barcode})."
                });
            }

            if (p.IsExpiringSoonOrExpired)
            {
                AlertsList.Add(new AlertMessage
                {
                    Icon = "⏰",
                    Title = $"Expiring Soon: {p.Name}",
                    Description = $"Expires on {p.ExpirationDate:yyyy-MM-dd} (Barcode: {p.Barcode})."
                });
            }
        }

        AlertCount = AlertsList.Count;
        OnPropertyChanged(nameof(HasAlerts));
        OnPropertyChanged(nameof(AlertButtonColor));
    }

    public async Task ProcessBarcodeAsync(string barcode)
    {
        var matches = (await _productRepository.GetByBarcodeAsync(barcode))
            .Where(p => p.StockQuantity > 0m)
            .Select(p => new Product
            {
                Id = p.Id,
                Barcode = p.Barcode,
                Name = p.Name,
                Price = p.Price,
                StockQuantity = p.StockQuantity,
                ExpirationDate = p.ExpirationDate,
                BaseUnit = p.BaseUnit
            })
            .ToList();

        if (matches.Count == 0)
        {
            ScanResultMessage = $"❌ Product not found or out of stock: {barcode}";
            return;
        }

        if (matches.Count == 1)
        {
            ProcessSelectedProduct(matches[0]);
            return;
        }

        MatchingBatches.Clear();
        foreach (var m in matches) MatchingBatches.Add(m);
        SelectedBatch = MatchingBatches.FirstOrDefault();
        IsBatchSelectOpen = true;
    }

    [RelayCommand]
    public void AddDirectlyToCart(Product? product)
    {
        if (product is not null) ProcessSelectedProduct(product);
    }

    [RelayCommand]
    public void EditProduct(Product? product)
    {
        if (product is not null) _inventory.EditProduct(product);
    }

    [RelayCommand]
    public async Task DeleteProductAsync(Product? product)
    {
        if (product is null) return;
        await _productRepository.DeleteBatchAsync(product.Id);
        await RefreshInventoryAsync();
        await _inventory.RefreshAsync();
    }

    [RelayCommand]
    public void OpenNewProductForm() => _inventory.OpenNewProductForm();

    public void SelectBatchForCart(Product? selectedBatch)
    {
        if (selectedBatch is null) return;
        IsBatchSelectOpen = false;
        ProcessSelectedProduct(selectedBatch);
    }

    public void MoveBatchSelection(int delta)
    {
        if (MatchingBatches.Count == 0) return;
        var currentIndex = SelectedBatch is null ? -1 : MatchingBatches.IndexOf(SelectedBatch);
        var nextIndex = Math.Clamp(currentIndex + delta, 0, MatchingBatches.Count - 1);
        SelectedBatch = MatchingBatches[nextIndex];
    }

    public void ConfirmSelectedBatch()
    {
        if (SelectedBatch is not null) SelectBatchForCart(SelectedBatch);
    }

    [RelayCommand]
    public void CancelBatchSelect() => IsBatchSelectOpen = false;

    public void ProcessSelectedProduct(Product product)
    {
        PromptProduct = product;
        PromptInputQuantity = "1";

        PromptAvailableUnits.Clear();
        foreach (var u in UnitOfMeasure.GetAvailableDisplayUnits(product.BaseUnit))
        {
            PromptAvailableUnits.Add(u);
        }

        PromptSelectedUnit = PromptAvailableUnits.First();
        UpdatePromptPreview();
        IsQuantityPromptOpen = true;
    }

    private void UpdatePromptPreview()
    {
        if (PromptProduct is null)
        {
            PromptPreviewText = string.Empty;
            return;
        }

        if (!decimal.TryParse(PromptInputQuantity, out var inputQty) || inputQty <= 0m)
        {
            PromptPreviewText = "Enter a valid quantity > 0";
            return;
        }

        var baseQty = UnitOfMeasure.ToBaseQuantity(inputQty, PromptSelectedUnit);
        var lineTotal = PromptProduct.Price * baseQty;

        PromptPreviewText = PromptSelectedUnit != PromptProduct.BaseUnit
            ? $"= {baseQty:0.###} {PromptProduct.BaseUnit}  •  Line Total: Rs. {lineTotal:N2}"
            : $"Line Total: Rs. {lineTotal:N2}  •  In Stock: {PromptProduct.StockQuantity:0.###} {PromptProduct.BaseUnit}";
    }

    [RelayCommand]
    public void CycleUnit()
    {
        if (IsQuantityPromptOpen)
        {
            if (PromptAvailableUnits.Count <= 1) return;
            var idx = PromptAvailableUnits.IndexOf(PromptSelectedUnit);
            PromptSelectedUnit = PromptAvailableUnits[(idx + 1) % PromptAvailableUnits.Count];
            return;
        }

        var target = SelectedCartItem ?? CurrentBill.LastOrDefault();
        if (target is null) return;

        if (target.TryToggleUnit())
        {
            SelectedCartItem = target;
            ScanResultMessage = $"🔄 {target.Item.Name}: switched display unit to {target.DisplayUnit}";
        }
        else
        {
            ScanResultMessage = $"ℹ️ {target.Item.Name} only uses '{target.Item.BaseUnit}'.";
        }
    }

    public void SelectUnitIndex(int index)
    {
        if (IsQuantityPromptOpen)
        {
            if (index >= 0 && index < PromptAvailableUnits.Count)
            {
                PromptSelectedUnit = PromptAvailableUnits[index];
            }
            return;
        }

        var target = SelectedCartItem ?? CurrentBill.LastOrDefault();
        if (target is null) return;

        var units = UnitOfMeasure.GetAvailableDisplayUnits(target.Item.BaseUnit);
        if (index >= 0 && index < units.Count)
        {
            target.RefreshDisplayUnit(units[index]);
            SelectedCartItem = target;
            ScanResultMessage = $"🔄 {target.Item.Name}: display unit set to {target.DisplayUnit}";
        }
    }

    [RelayCommand]
    public async Task ConfirmQuantityAsync()
    {
        if (PromptProduct is null || !decimal.TryParse(PromptInputQuantity, out var inputQty) || inputQty <= 0m)
        {
            return;
        }

        var actualBaseQuantity = UnitOfMeasure.ToBaseQuantity(inputQty, PromptSelectedUnit);
        if (!await _productRepository.TryDeductStockAsync(PromptProduct.Id, actualBaseQuantity))
        {
            var fresh = await _productRepository.GetByIdAsync(PromptProduct.Id);
            ScanResultMessage = $"⚠️ Not enough stock! Only {fresh?.StockQuantity ?? 0m} {fresh?.BaseUnit ?? PromptProduct.BaseUnit} left.";
            IsQuantityPromptOpen = false;
            return;
        }

        var existing = CurrentBill.FirstOrDefault(c => c.Item.Id == PromptProduct.Id);
        if (existing is not null)
        {
            existing.Quantity += actualBaseQuantity;
            existing.RefreshDisplayUnit(PromptSelectedUnit);
            SelectedCartItem = existing;
        }
        else
        {
            var newItem = new CartItem(PromptProduct, actualBaseQuantity, "", PromptSelectedUnit);
            newItem.RefreshDisplayUnit(PromptSelectedUnit);
            CurrentBill.Add(newItem);
            SelectedCartItem = newItem;
        }

        RecalculateTotal();
        ScanResultMessage = $"✅ Added: {SelectedCartItem.DisplayUnit} {PromptProduct.Name}";
        await RefreshInventoryAsync();
        await _inventory.RefreshAsync();
        IsQuantityPromptOpen = false;
    }

    [RelayCommand]
    public void CancelQuantityPrompt() => IsQuantityPromptOpen = false;

    [RelayCommand]
    public async Task RemoveFromCartAsync(CartItem? cartItem)
    {
        if (cartItem is null) return;
        await _productRepository.RestoreStockAsync(cartItem.Item.Id, cartItem.Item.Barcode, cartItem.Quantity);
        CurrentBill.Remove(cartItem);
        if (SelectedCartItem == cartItem) SelectedCartItem = CurrentBill.LastOrDefault();
        RecalculateTotal();
        await RefreshInventoryAsync();
        await _inventory.RefreshAsync();
    }

    private void RecalculateTotal()
    {
        var totals = BillingCalculator.Calculate(
            CurrentBill.Select(item => new BillingLineInput(item.Item.Price, item.Quantity)),
            DiscountPercentage,
            IsDiscountEnabled,
            TaxPercentage,
            IsTaxEnabled);

        SubTotal = totals.SubTotal;
        DiscountAmount = totals.DiscountAmount;
        TaxAmount = totals.TaxAmount;
        BillTotal = totals.GrandTotal;
        OnAmountTenderedInputChanged(AmountTenderedInput);
    }

    [RelayCommand]
    public void SuspendCurrentBill()
    {
        if (!CurrentBill.Any()) return;
        var parked = new SuspendedCart
        {
            TotalAmount = BillTotal,
            Items = new ObservableCollection<CartItem>(CurrentBill)
        };
        SuspendedBills.Add(parked);
        CurrentBill.Clear();
        SelectedCartItem = null;
        RecalculateTotal();
        SaveParkedBills();
        ScanResultMessage = $"⏸️ Bill #{parked.Id} parked.";
    }

    [RelayCommand]
    public void OpenSuspendedBills() => IsSuspendedBillsOpen = true;

    [RelayCommand]
    public void CloseSuspendedBills() => IsSuspendedBillsOpen = false;

    [RelayCommand]
    public void ResumeBill(SuspendedCart? cart)
    {
        if (cart is null) return;
        foreach (var item in cart.Items) CurrentBill.Add(item);
        SuspendedBills.Remove(cart);
        IsSuspendedBillsOpen = false;
        RecalculateTotal();
        SaveParkedBills();
    }

    [RelayCommand]
    public async Task DeleteSuspendedBillAsync(SuspendedCart? cart)
    {
        if (cart is null) return;
        foreach (var item in cart.Items)
        {
            await _productRepository.RestoreStockAsync(item.Item.Id, item.Item.Barcode, item.Quantity);
        }
        SuspendedBills.Remove(cart);
        SaveParkedBills();
        await RefreshInventoryAsync();
        await _inventory.RefreshAsync();
    }

    [RelayCommand]
    public void OpenAlerts() => IsAlertsOpen = true;

    [RelayCommand]
    public void CloseAlerts() => IsAlertsOpen = false;

    [RelayCommand]
    public void OpenPayment()
    {
        if (!CurrentBill.Any())
        {
            ScanResultMessage = "⚠️ Empty bill!";
            return;
        }

        AmountTenderedInput = string.Empty;
        ChangeDue = 0m;
        PaymentMessage = "Enter cash amount...";
        CustomerPhone = string.Empty;
        CustomerDetails = IsLoyaltyEnabled ? "No customer selected." : "System disabled.";
        _currentCustomer = null;
        IsPaymentOpen = true;
    }

    [RelayCommand]
    public void CancelPayment() => IsPaymentOpen = false;

    [RelayCommand]
    public async Task SearchCustomerAsync()
    {
        var result = await _findOrCreateCustomer.ExecuteAsync(CustomerPhone);
        if (result.IsFailure)
        {
            CustomerDetails = $"⚠️ {result.Error.Message}";
            return;
        }

        _currentCustomer = result.Value.Customer;
        CustomerDetails = result.Value.IsNewCustomer
            ? "✨ New Customer Created | Points: 0"
            : $"✅ Found: {_currentCustomer.Name} | Points: {_currentCustomer.LoyaltyPoints}";
    }

    [RelayCommand]
    public async Task FinalizeSaleAsync()
    {
        if (!decimal.TryParse(AmountTenderedInput, out var tendered))
        {
            PaymentMessage = "❌ Enter a valid cash amount.";
            return;
        }

        var lines = CurrentBill.Select(c => new CartLineDto(
            c.Item.Id,
            c.Item.Barcode,
            c.Item.Name,
            c.Item.Price,
            c.Quantity,
            c.Item.BaseUnit,
            c.TotalPrice)).ToList();

        var result = await _checkoutOrder.ExecuteAsync(new CheckoutRequestDto(
            lines,
            DiscountPercentage,
            IsDiscountEnabled,
            TaxPercentage,
            IsTaxEnabled,
            IsLoyaltyEnabled,
            tendered,
            _currentCustomer?.Id,
            CurrentEmployeeId,
            CurrentEmployeeName));

        if (result.IsFailure)
        {
            PaymentMessage = $"❌ {result.Error.Message}";
            return;
        }

        ReceiptText = result.Value.ReceiptText;
        IsPaymentOpen = false;
        IsReceiptOpen = true;
        CurrentBill.Clear();
        SelectedCartItem = null;
        _currentCustomer = null;
        CustomerPhone = string.Empty;
        CustomerDetails = IsLoyaltyEnabled ? "No customer selected." : "System disabled.";
        DiscountPercentage = 0m;
        TaxPercentage = 0m;
        RecalculateTotal();
        ScanResultMessage = "✅ Sale Complete.";
        await RefreshInventoryAsync();
        await _inventory.RefreshAsync();
    }

    [RelayCommand]
    public void CloseReceipt() => IsReceiptOpen = false;

    public bool CloseTopModal()
    {
        if (IsBatchSelectOpen) { IsBatchSelectOpen = false; return true; }
        if (IsQuantityPromptOpen) { IsQuantityPromptOpen = false; return true; }
        if (IsPaymentOpen) { IsPaymentOpen = false; return true; }
        if (IsReceiptOpen) { IsReceiptOpen = false; return true; }
        if (IsSuspendedBillsOpen) { IsSuspendedBillsOpen = false; return true; }
        if (IsAlertsOpen) { IsAlertsOpen = false; return true; }
        if (_inventory.IsFormOpen) { _inventory.IsFormOpen = false; return true; }
        return false;
    }

    public void ClearOnLogout()
    {
        CurrentBill.Clear();
        SelectedCartItem = null;
        IsAdmin = false;
        CanManageInventory = false;
        CanConfigureDiscounts = false;
        CurrentEmployeeId = null;
        CurrentEmployeeName = string.Empty;
        RecalculateTotal();
    }

    private void SaveParkedBills()
        => File.WriteAllText(ParkedBillsFile, JsonSerializer.Serialize(SuspendedBills));

    private void LoadParkedBills()
    {
        if (!File.Exists(ParkedBillsFile)) return;
        try
        {
            var items = JsonSerializer.Deserialize<List<SuspendedCart>>(File.ReadAllText(ParkedBillsFile));
            if (items is null) return;
            SuspendedBills.Clear();
            foreach (var item in items) SuspendedBills.Add(item);
        }
        catch
        {
            // Ignore malformed parked bills file
        }
    }
}
