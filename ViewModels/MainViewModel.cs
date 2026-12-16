using Avalonia;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Data.Sqlite;
using static Microsoft.Data.Sqlite.SqliteConnection;
using System.Collections;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.IO;
using Microsoft.EntityFrameworkCore;
using StoreBillingDesktop.Data;
using StoreBillingDesktop.Models;
using System.Text.Json;
using System.Collections.Generic;

namespace StoreBillingDesktop.ViewModels;

public partial class MainViewModel : ObservableObject
{
    public ObservableCollection<CartItem> CurrentBill { get; } = new();
    public ObservableCollection<Product> InventoryList { get; } = new();
    public ObservableCollection<Order> SalesHistory { get; } = new();
    public ObservableCollection<AlertMessage> AlertsList { get; } = new();
    public ObservableCollection<SuspendedCart> SuspendedBills { get; } = new();

    // --- SECURITY ---
    [ObservableProperty] private bool _isLoggedIn = false;
    [ObservableProperty] private bool _isAdmin = false;
    [ObservableProperty] private string _loginPin = "";
    [ObservableProperty] private string _loginMessage = "Enter your secure PIN to access the terminal.";

    [ObservableProperty] private bool _isHomeViewOpen = true;
    [ObservableProperty] private bool _isReportsViewOpen = false;
    [ObservableProperty] private bool _isSettingsViewOpen = false;

    [ObservableProperty] private string _homeNavColor = "#374151"; // Active by default
    [ObservableProperty] private string _reportsNavColor = "Transparent";
    [ObservableProperty] private string _settingsNavColor = "Transparent";

    // --- GLOBAL SETTINGS ---
    [ObservableProperty] private bool _isLoyaltyEnabled = true;
    [ObservableProperty] private bool _isDiscountEnabled = true;
    [ObservableProperty] private bool _isTaxEnabled = true;
    public string[] ThemeOptions { get; } = { "System Default", "Light", "Dark" };
    private string _selectedTheme = "System Default";
    public string SelectedTheme
    {
        get => _selectedTheme;
        set
        {
            if (SetProperty(ref _selectedTheme, value))
            {
                ApplyTheme(value);
                SaveSettings();
            }
        }
    }

    // --- BILLING / MATH ---
    [ObservableProperty] private string _scanResultMessage = "Ready for next scan...";
    [ObservableProperty] private decimal _subTotal = 0.00m;
    [ObservableProperty] private decimal _discountPercentage = 0.00m;
    [ObservableProperty] private decimal _discountAmount = 0.00m;
    [ObservableProperty] private decimal _taxPercentage = 0.00m;
    [ObservableProperty] private decimal _taxAmount = 0.00m;
    [ObservableProperty] private decimal _billTotal = 0.00m;
    [ObservableProperty] private string _billingQuantity = "1";

    // --- CUSTOMER LOYALTY ---
    [ObservableProperty] private string _customerPhone = "";
    [ObservableProperty] private string _customerDetails = "No customer selected.";
    private Customer? _currentCustomer = null; 

    public string[] UnitTypes { get; } = { "Unit", "Kg", "L" };
    [ObservableProperty] private string _newBaseUnit = "Unit";

    [ObservableProperty] private bool _isQuantityPromptOpen = false;
    [ObservableProperty] private Product? _promptProduct;
    [ObservableProperty] private string _promptInputQuantity = "1";
    [ObservableProperty] private string _promptSelectedUnit = "";
    private string _promptPreviewText = "";
    public string PromptPreviewText
    {
        get => _promptPreviewText;
        set => SetProperty(ref _promptPreviewText, value);
    }

    private CartItem? _selectedCartItem;
    public CartItem? SelectedCartItem
    {
        get => _selectedCartItem;
        set => SetProperty(ref _selectedCartItem, value);
    }
    public ObservableCollection<string> PromptAvailableUnits { get; } = new();

    // --- FORMS & POP-UPS ---
    [ObservableProperty] private string _newBarcode = "";
    [ObservableProperty] private string _newName = "";
    [ObservableProperty] private string _newPrice = "";
    [ObservableProperty] private string _newQuantity = "";
    [ObservableProperty] private DateTime? _newExpirationDate; 
    [ObservableProperty] private string _adminMessage = "";
    [ObservableProperty] private string _searchQuery = "";
    
    [ObservableProperty] private bool _isFormOpen = false;
    [ObservableProperty] private bool _isReceiptOpen = false;
    [ObservableProperty] private string _receiptText = "";
    [ObservableProperty] private bool _isPaymentOpen = false;
    [ObservableProperty] private string _amountTenderedInput = "";
    [ObservableProperty] private decimal _changeDue = 0.00m;
    [ObservableProperty] private string _paymentMessage = "Enter cash amount...";
    [ObservableProperty] private bool _isSuspendedBillsOpen = false;

    [ObservableProperty] private decimal _totalRevenue = 0.00m;
    [ObservableProperty] private bool _isAlertsOpen = false;
    [ObservableProperty] private int _alertCount = 0;
    [ObservableProperty] private bool _hasAlerts = false;
    [ObservableProperty] private string _alertButtonColor = "#9CA3AF";

    [ObservableProperty] private string _reportSearchOrderId = string.Empty;
    [ObservableProperty] private DateTime? _reportFilterDate = null;

    [ObservableProperty] private bool _isConfirmClearDBOpen = false;

    [ObservableProperty] private bool _isInventoryViewOpen = false;
    [ObservableProperty] private string _inventoryNavColor = "Transparent";

    [ObservableProperty] private bool _isBatchSelectOpen = false;
    private Product? _selectedBatch;
    public Product? SelectedBatch
    {
        get => _selectedBatch;
        set => SetProperty(ref _selectedBatch, value);
    }

    public ObservableCollection<Product> MatchingBatches { get; set; } = new();
    [RelayCommand]
    public void SelectBatchForCart(Product? selectedBatch)
    {
        if (selectedBatch == null) return;
        IsBatchSelectOpen = false;

        // Pass the chosen batch directly into your existing cart/quantity logic!
        // (Replace ProcessSelectedProduct with your existing method or quantity prompt logic)
        ProcessSelectedProduct(selectedBatch);
    }

    public void MoveBatchSelection(int delta)
    {
        if (MatchingBatches.Count == 0) return;
        int currentIndex = SelectedBatch != null ? MatchingBatches.IndexOf(SelectedBatch) : -1;
        int nextIndex = currentIndex < 0
            ? 0
            : (currentIndex + delta + MatchingBatches.Count) % MatchingBatches.Count;
        SelectedBatch = MatchingBatches[nextIndex];
    }

    public void ConfirmSelectedBatch()
    {
        if (SelectedBatch != null)
        {
            SelectBatchForCart(SelectedBatch);
        }
    }

    [RelayCommand]
    public void CancelBatchSelect() => IsBatchSelectOpen = false;

    partial void OnReportSearchOrderIdChanged(string value) => ApplyReportFilters();
    partial void OnReportFilterDateChanged(DateTime? value) => ApplyReportFilters();

    [RelayCommand]
    private void ClearReportFilters()
    {
        ReportSearchOrderId = string.Empty;
        ReportFilterDate = null;
    }

    public ObservableCollection<DailySalesGroup> GroupedSalesHistory { get; set; } = new();

    public MainViewModel()
    {
        LoadSettings();
        LoadParkedBills();
        RefreshInventory();
    }
    
    private sealed class AppSettings
    {
        public bool Loyalty { get; set; } = true;
        public bool Discount { get; set; } = true;
        public bool Tax { get; set; } = true;
        public string Theme { get; set; } = "System Default";
    }

    // --- PERSISTENCE & DATA SAVING ---
    private void LoadSettings()
    {
        if (File.Exists("settings.json"))
        {
            try
            {
                var json = File.ReadAllText("settings.json");
                var settings = JsonSerializer.Deserialize<AppSettings>(json);
                if (settings != null)
                {
                    IsLoyaltyEnabled = settings.Loyalty;
                    IsDiscountEnabled = settings.Discount;
                    IsTaxEnabled = settings.Tax;
                    if (ThemeOptions.Contains(settings.Theme))
                    {
                        SelectedTheme = settings.Theme;
                    }
                }
            }
            catch { } // If file is corrupted, it just uses the defaults
        }

        ApplyTheme(SelectedTheme);
    }

    private void SaveSettings()
    {
        var settings = new AppSettings
        {
            Loyalty = IsLoyaltyEnabled,
            Discount = IsDiscountEnabled,
            Tax = IsTaxEnabled,
            Theme = SelectedTheme
        };
        File.WriteAllText("settings.json", JsonSerializer.Serialize(settings));
    }

    private static void ApplyTheme(string themeName)
    {
        if (Application.Current == null) return;
        Application.Current.RequestedThemeVariant = themeName switch
        {
            "Light" => ThemeVariant.Light,
            "Dark" => ThemeVariant.Dark,
            _ => ThemeVariant.Default
        };
    }

    private void SaveParkedBills() => File.WriteAllText("parked_bills.json", JsonSerializer.Serialize(SuspendedBills));

    private void LoadParkedBills()
    {
        if (File.Exists("parked_bills.json"))
        {
            try {
                var json = File.ReadAllText("parked_bills.json");
                var loaded = JsonSerializer.Deserialize<ObservableCollection<SuspendedCart>>(json);
                if (loaded != null) foreach (var cart in loaded) SuspendedBills.Add(cart);
            } catch { }
        }
    }

    [RelayCommand]
    public void Navigate(string viewName)
    {
        IsHomeViewOpen = viewName == "Home";
        IsInventoryViewOpen = viewName == "Inventory";
        IsReportsViewOpen = viewName == "Reports";
        IsSettingsViewOpen = viewName == "Settings";

        // Update the button background colors dynamically!
        HomeNavColor = IsHomeViewOpen ? "#374151" : "Transparent";
        InventoryNavColor = IsInventoryViewOpen ? "#374151" : "Transparent";
        ReportsNavColor = IsReportsViewOpen ? "#374151" : "Transparent";
        SettingsNavColor = IsSettingsViewOpen ? "#374151" : "Transparent";

        // Auto-refresh data when switching tabs
        if (viewName == "Reports") RefreshReports();
        if (viewName == "Inventory") RefreshInventory();
    }

    //AUTOFILL WHEN SCANNING A BARCODE
    partial void OnNewBarcodeChanged(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return;

        using var db = new AppDbContext();
        // find the most recent added batch
        var existingProduct = db.Products
        .Where(p => p.Barcode == value.Trim())
        .OrderByDescending(p => p.Id)
        .FirstOrDefault();

        if (existingProduct != null)
        {
            NewName = existingProduct.Name;
            NewPrice = existingProduct.Price.ToString("0.00");
            NewBaseUnit = existingProduct.BaseUnit;
            ScanResultMessage = $"✨ Loaded {existingProduct.Name} ({existingProduct.BaseUnit}). Enter qty or adjust price/expiry.";
        }
    }

    private void RefreshReports()
    {
        using var db = new AppDbContext();

        // 1. Fetch the raw orders and their items from the database
        var orders = db.Orders
            .Include(o => o.OrderItems)
            .OrderByDescending(o => o.OrderDate)
            .ToList();

        // 2. Keep SalesHistory and TotalRevenue updated (used by your CSV Export and top banner)
        SalesHistory.Clear();
        foreach (var order in orders)
        {
            SalesHistory.Add(order);
        }

        ApplyReportFilters();
        TotalRevenue = orders.Sum(o => o.TotalAmount);

        // 3. Group the fetched orders by calendar day for the UI
        var groups = orders
            .GroupBy(order => order.OrderDate.Date)
            .OrderByDescending(g => g.Key)
            .Select(g => new DailySalesGroup
            {
                Date = g.Key,
                Orders = g.OrderByDescending(o => o.OrderDate).ToList()
            });

        GroupedSalesHistory.Clear();
        foreach (var group in groups)
        {
            GroupedSalesHistory.Add(group);
        }

    }
    
    private void ApplyReportFilters()
    {
        IEnumerable<Order> filtered = SalesHistory;
        // filter 1. search by bill ID
        if (!string.IsNullOrWhiteSpace(ReportSearchOrderId))
        {
            var cleanSearch = ReportSearchOrderId.Trim().Replace("#", "");
            filtered = filtered.Where(o => o.Id.ToString().Contains(cleanSearch));
        }

        // filter 2. filter by date
        if (ReportFilterDate.HasValue)
        {
            filtered = filtered.Where(o => o.OrderDate.Date == ReportFilterDate.Value.Date);
        }

        var filteredList = filtered.ToList();

        // update banner to show the revenue of the filtered list
        TotalRevenue = filteredList.Sum(o => o.TotalAmount);

        // Group the filtered List by date for the UI
        var groups = filteredList
            .GroupBy(order => order.OrderDate.Date)
            .OrderByDescending(g => g.Key)
            .Select(g => new DailySalesGroup
            {
                Date = g.Key,
                Orders = g.OrderByDescending(o => o.OrderDate).ToList()
            });

        GroupedSalesHistory.Clear();
        foreach (var group in groups)
        {
            GroupedSalesHistory.Add(group);
        }
    }

    // --- SETTINGS TRIGGERS ---
    partial void OnIsLoyaltyEnabledChanged(bool value)
    {
        SaveSettings();
        if (!value) { CustomerPhone = ""; CustomerDetails = "System disabled."; _currentCustomer = null; }
        else { CustomerDetails = "No customer selected."; }
    }
    partial void OnIsDiscountEnabledChanged(bool value) { 
        SaveSettings();
        if(!value) DiscountPercentage = 0; RecalculateTotal(); 
        }
    partial void OnIsTaxEnabledChanged(bool value) { 
        SaveSettings();
        if(!value) TaxPercentage = 0; RecalculateTotal(); 
        }
    partial void OnDiscountPercentageChanged(decimal value) => RecalculateTotal();
    partial void OnTaxPercentageChanged(decimal value) => RecalculateTotal();


    // --- SECURITY ---
    [RelayCommand]
    public void Login()
    {
        if (LoginPin == "1234") { IsAdmin = true; IsLoggedIn = true; LoginMessage = ""; LoginPin = ""; Navigate("Home"); }
        else if (LoginPin == "0000") { IsAdmin = false; IsLoggedIn = true; LoginMessage = ""; LoginPin = ""; Navigate("Home"); }
        else { LoginMessage = "❌ Incorrect PIN. Access Denied."; LoginPin = ""; }
    }

    [RelayCommand]
    public void Logout()
    {
        IsLoggedIn = false; IsAdmin = false; Navigate("Home");
        CurrentBill.Clear(); RecalculateTotal(); LoginMessage = "Enter your secure PIN to access the terminal.";
    }

    // --- DATA MANAGEMENT ---
    [RelayCommand]
    public void BackupDatabase()
    {
        try
        {
            string desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            string backupFolder = Path.Combine(desktopPath, "POS_Backups");
            if (!Directory.Exists(backupFolder)) Directory.CreateDirectory(backupFolder);

            string destinationPath = Path.Combine(backupFolder, $"Database_Backup_{DateTime.Now:yyyy-MMM-dd_HH-mm-ss}.db");

            // If a file with the exact same second timestamp exists, delete it first 
            // because VACUUM INTO requires the target file to not exist yet.
            if (File.Exists(destinationPath)) File.Delete(destinationPath);

            using (var db = new AppDbContext())
            {
                // Escape single quotes in the Windows path (e.g., C:\Users\Asitha's PC\...)
                string safePath = destinationPath.Replace("'", "''");

                // Safely merges store_billing.db and store_billing.db-wal into a clean standalone file
                db.Database.ExecuteSqlRaw($"VACUUM INTO '{safePath}';");
            }

            ScanResultMessage = "✅ Database backed up to Desktop/POS_Backups!";
        }
        catch (Exception ex)
        {
            ScanResultMessage = $"❌ Backup failed: {ex.Message}";
        }
    }
    
    public void RestoreDatabase(string backupFilePath)
    {
        try
        {
            // 1. Release all active SQLite file locks held by .NET
            SqliteConnection.ClearAllPools();
            GC.Collect();
            GC.WaitForPendingFinalizers();

            // 2. Delete the leftover WAL/SHM logs so they don't corrupt the restored file
            if (File.Exists("store_billing.db-wal")) File.Delete("store_billing.db-wal");
            if (File.Exists("store_billing.db-shm")) File.Delete("store_billing.db-shm");

            // 3. Overwrite the database with the backup
            File.Copy(backupFilePath, "store_billing.db", overwrite: true);

            // 4. Reload the UI data
            RefreshInventory();
            RefreshReports();
            ScanResultMessage = "✅ Database restored successfully!";
        }
        catch (Exception ex)
        {
            ScanResultMessage = $"❌ Restore failed: {ex.Message}";
        }
    }

    [RelayCommand]
    public void ExportSalesToCSV()
    {
        try
        {
            using var db = new AppDbContext();
            var orders = db.Orders.OrderByDescending(o => o.OrderDate).ToList();
            string desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            string exportFolder = Path.Combine(desktopPath, "POS_Reports");
            if (!Directory.Exists(exportFolder)) Directory.CreateDirectory(exportFolder);
            string filePath = Path.Combine(exportFolder, $"SalesReport_{DateTime.Now:yyyy-MMM-dd_HH-mm-ss}.csv");
            var sb = new StringBuilder();
            sb.AppendLine("Order ID,Date,Subtotal,Discount,Tax,Grand Total");
            foreach (var order in orders) sb.AppendLine($"{order.Id},{order.OrderDate:yyyy-MM-dd HH:mm},{order.SubTotal},{order.DiscountAmount},{order.TaxAmount},{order.TotalAmount}");
            File.WriteAllText(filePath, sb.ToString());
            ScanResultMessage = $"✅ Sales exported to Desktop/POS_Reports!";
        }
        catch (Exception ex) { ScanResultMessage = $"❌ CSV Export failed: {ex.Message}"; }
    }

    // --- EVERYTHING ELSE (Remains identical to previous steps) ---
    partial void OnSearchQueryChanged(string value) => RefreshInventory();
    private void RefreshInventory()
    {
        using var db = new AppDbContext(); var query = db.Products.AsQueryable();
        if (!string.IsNullOrWhiteSpace(SearchQuery)) query = query.Where(p => p.Name.ToLower().Contains(SearchQuery.ToLower()) || p.Barcode.Contains(SearchQuery));
        InventoryList.Clear(); foreach (var p in query.ToList()) InventoryList.Add(p);
        RefreshAlerts();
    }
    private void RefreshAlerts()
    {
        AlertsList.Clear(); var today = DateTime.Now.Date; var thirtyDays = today.AddDays(30);
        foreach (var product in InventoryList)
        {
            if (product.StockQuantity <= 5m) AlertsList.Add(new AlertMessage { Title = "Low Stock", Description = $"{product.Name} is running out!", Icon = "📉" });
            if (product.ExpirationDate.HasValue)
            {
                var expDate = product.ExpirationDate.Value.Date;
                if (expDate <= today) AlertsList.Add(new AlertMessage { Title = "Expired!", Description = $"{product.Name} expired.", Icon = "❌" });
                else if (expDate <= thirtyDays) AlertsList.Add(new AlertMessage { Title = "Expiring Soon", Description = $"{product.Name} expires in {(expDate - today).Days} days.", Icon = "⏳" });
            }
        }
        AlertCount = AlertsList.Count; HasAlerts = AlertCount > 0; AlertButtonColor = HasAlerts ? "#EF4444" : "#9CA3AF"; 
    }

    [RelayCommand] public void OpenAlerts() => IsAlertsOpen = true;
    [RelayCommand] public void CloseAlerts() => IsAlertsOpen = false;

    public void ProcessBarcode(string barcode)
    {
        using var db = new AppDbContext();
        var activeBatches = db.Products
            .Where(p => p.Barcode == barcode && p.StockQuantity > 0)
            .OrderBy(p => p.Price)
            .ThenBy(p => p.ExpirationDate)
            .ToList();

        if (activeBatches.Count == 0)
        {
            ScanResultMessage = $"❌ Not found or out of stock: {barcode}";
        }
        else if (activeBatches.Count == 1)
        {
            ProcessSelectedProduct(activeBatches[0]);
        }
        else
        {
            MatchingBatches.Clear();
            foreach (var batch in activeBatches) MatchingBatches.Add(batch);
            SelectedBatch = MatchingBatches.FirstOrDefault();
            IsBatchSelectOpen = true;
        }
    }

    public void ProcessSelectedProduct(Product product)
    {
        PromptProduct = product;
        PromptInputQuantity = "1";

        PromptAvailableUnits.Clear();
        if (product.BaseUnit == "Kg") { PromptAvailableUnits.Add("Kg"); PromptAvailableUnits.Add("g"); }
        else if (product.BaseUnit == "L") { PromptAvailableUnits.Add("L"); PromptAvailableUnits.Add("ml"); }
        else { PromptAvailableUnits.Add("Unit"); }

        PromptSelectedUnit = PromptAvailableUnits.First();
        UpdatePromptPreview();
        IsQuantityPromptOpen = true;
    }

    partial void OnPromptInputQuantityChanged(string value) => UpdatePromptPreview();
    partial void OnPromptSelectedUnitChanged(string value) => UpdatePromptPreview();

    private void UpdatePromptPreview()
    {
        if (PromptProduct == null)
        {
            PromptPreviewText = "";
            return;
        }

        if (!decimal.TryParse(PromptInputQuantity, out decimal inputQty) || inputQty <= 0)
        {
            PromptPreviewText = "Enter a valid quantity > 0";
            return;
        }

        decimal baseQty = (PromptSelectedUnit == "g" || PromptSelectedUnit == "ml")
            ? inputQty / 1000m
            : inputQty;
        decimal lineTotal = PromptProduct.Price * baseQty;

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
            int idx = PromptAvailableUnits.IndexOf(PromptSelectedUnit);
            PromptSelectedUnit = PromptAvailableUnits[(idx + 1) % PromptAvailableUnits.Count];
            return;
        }

        var target = SelectedCartItem ?? CurrentBill.LastOrDefault();
        if (target == null) return;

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
        if (target == null) return;

        string? desiredUnit = index switch
        {
            0 => target.Item.BaseUnit,
            1 => target.Item.BaseUnit == "Kg" ? "g" : target.Item.BaseUnit == "L" ? "ml" : null,
            _ => null
        };

        if (desiredUnit == null) return;
        target.RefreshDisplayUnit(desiredUnit);
        SelectedCartItem = target;
        ScanResultMessage = $"🔄 {target.Item.Name}: display unit set to {target.DisplayUnit}";
    }
    
    [RelayCommand]
    public void ConfirmQuantity()
    {
        if (PromptProduct == null || !decimal.TryParse(PromptInputQuantity, out decimal inputQty) || inputQty <= 0) return;

        // Calculate the actual base quantity. (e.g. 500g becomes 0.5 Kg)
        decimal actualBaseQuantity = inputQty;
        if (PromptSelectedUnit == "g" || PromptSelectedUnit == "ml")
        {
            actualBaseQuantity = inputQty / 1000m;
        }

        using var db = new AppDbContext();
        var dbProduct = db.Products.Find(PromptProduct.Id);
        
        if (dbProduct != null && dbProduct.StockQuantity >= actualBaseQuantity)
        {
            // Deduct stock from DB
            dbProduct.StockQuantity -= actualBaseQuantity; 
            db.SaveChanges();

            // Check if this exact product batch is already in cart
            var existing = CurrentBill.FirstOrDefault(c => c.Item.Id == PromptProduct.Id);
            if (existing != null) 
            {
                existing.Quantity += actualBaseQuantity;
                existing.RefreshDisplayUnit(PromptSelectedUnit);
                SelectedCartItem = existing;
            } 
            else 
            {
                var newItem = new CartItem(dbProduct, actualBaseQuantity, "", PromptSelectedUnit);
                newItem.RefreshDisplayUnit(PromptSelectedUnit);
                CurrentBill.Add(newItem);
                SelectedCartItem = newItem;
            }

            RecalculateTotal(); 
            ScanResultMessage = $"✅ Added: {SelectedCartItem.DisplayUnit} {dbProduct.Name}"; 
            RefreshInventory(); 
            IsQuantityPromptOpen = false;
        }
        else
        {
            ScanResultMessage = $"⚠️ Not enough stock! Only {dbProduct?.StockQuantity} {dbProduct?.BaseUnit} left.";
            IsQuantityPromptOpen = false;
        }
    }

    [RelayCommand]
    public void CancelQuantityPrompt() => IsQuantityPromptOpen = false;

    private void RecalculateTotal()
    {
        SubTotal = CurrentBill.Sum(item => item.TotalPrice);
        DiscountAmount = IsDiscountEnabled ? SubTotal * (DiscountPercentage / 100m) : 0;
        decimal afterDiscount = SubTotal - DiscountAmount;
        TaxAmount = IsTaxEnabled ? afterDiscount * (TaxPercentage / 100m) : 0;
        BillTotal = afterDiscount + TaxAmount;
        OnAmountTenderedInputChanged(AmountTenderedInput);
    }

    [RelayCommand]
    public void RemoveFromCart(CartItem cartItem)
    {
        using var db = new AppDbContext();
        var product = db.Products.Find(cartItem.Item.Id)
            ?? db.Products.FirstOrDefault(p => p.Barcode == cartItem.Item.Barcode);
        if (product != null) { product.StockQuantity += cartItem.Quantity; db.SaveChanges(); }
        CurrentBill.Remove(cartItem);
        if (SelectedCartItem == cartItem) SelectedCartItem = CurrentBill.LastOrDefault();
        RecalculateTotal(); RefreshInventory();
    }

    [RelayCommand]
    public void SuspendCurrentBill()
    {
        if (!CurrentBill.Any()) return;
        var suspended = new SuspendedCart { TotalAmount = BillTotal };
        foreach (var item in CurrentBill) suspended.Items.Add(item);
        SuspendedBills.Add(suspended); CurrentBill.Clear(); SelectedCartItem = null; RecalculateTotal(); DiscountPercentage = 0; TaxPercentage = 0;
        ScanResultMessage = $"⏸️ Bill parked (ID: {suspended.Id}).";

        SaveParkedBills();
    }
    [RelayCommand] public void OpenSuspendedBills() => IsSuspendedBillsOpen = true;
    [RelayCommand] public void CloseSuspendedBills() => IsSuspendedBillsOpen = false;
    [RelayCommand]
    public void ResumeBill(SuspendedCart cart)
    {
        if (CurrentBill.Any()) { ScanResultMessage = "⚠️ Finish current bill first!"; IsSuspendedBillsOpen = false; return; }
        foreach (var item in cart.Items) CurrentBill.Add(item);
        SelectedCartItem = CurrentBill.LastOrDefault();
        SuspendedBills.Remove(cart); RecalculateTotal(); IsSuspendedBillsOpen = false; ScanResultMessage = $"▶️ Resumed Bill {cart.Id}";

        SaveParkedBills();
    }
    [RelayCommand]
    public void DeleteSuspendedBill(SuspendedCart cart)
    {
        using var db = new AppDbContext();
        foreach (var cartItem in cart.Items)
        {
            var product = db.Products.Find(cartItem.Item.Id)
                ?? db.Products.FirstOrDefault(p => p.Barcode == cartItem.Item.Barcode);
            if (product != null) product.StockQuantity += cartItem.Quantity;
        }
        db.SaveChanges(); SuspendedBills.Remove(cart); RefreshInventory();

        SaveParkedBills();
    }

    [RelayCommand]
    public void SearchCustomer()
    {
        if (string.IsNullOrWhiteSpace(CustomerPhone)) return;
        using var db = new AppDbContext(); var customer = db.Customers.FirstOrDefault(c => c.PhoneNumber == CustomerPhone);
        if (customer != null) { _currentCustomer = customer; CustomerDetails = $"✅ Found: {customer.Name} | Points: {customer.LoyaltyPoints}"; }
        else { _currentCustomer = new Customer { PhoneNumber = CustomerPhone }; db.Customers.Add(_currentCustomer); db.SaveChanges(); CustomerDetails = $"✨ New Customer Created | Points: 0"; }
    }

    partial void OnAmountTenderedInputChanged(string value)
    {
        if (decimal.TryParse(value, out decimal tendered)) { ChangeDue = tendered - BillTotal; PaymentMessage = ChangeDue < 0 ? "⚠️ Not enough cash!" : $"✅ Change Due: Rs. {ChangeDue:N2}"; }
        else { ChangeDue = 0; PaymentMessage = "Enter valid amount..."; }
    }

    [RelayCommand]
    public void OpenPayment() { if (!CurrentBill.Any()) { ScanResultMessage = "⚠️ Empty bill!"; return; } AmountTenderedInput = ""; ChangeDue = 0; PaymentMessage = "Enter cash amount..."; CustomerPhone = ""; CustomerDetails = "No customer selected."; _currentCustomer = null; IsPaymentOpen = true; }
    [RelayCommand] public void CancelPayment() => IsPaymentOpen = false;

    [RelayCommand]
    public void FinalizeSale()
    {
        if (!decimal.TryParse(AmountTenderedInput, out decimal tendered) || tendered < BillTotal) { PaymentMessage = "❌ Not enough cash."; return; }
        using var db = new AppDbContext();
        var newOrder = new Order { OrderDate = DateTime.Now, SubTotal = SubTotal, DiscountAmount = DiscountAmount, TaxAmount = TaxAmount, TotalAmount = BillTotal };
        var sb = new StringBuilder();
        sb.AppendLine("==================================\n    ◈  S U B C O U N T E R  ◈     \n            Sri Lanka             \n==================================\n" + $"Date: {newOrder.OrderDate:yyyy-MM-dd hh:mm tt}\n----------------------------------");
        foreach (var cartItem in CurrentBill)
        {
            newOrder.OrderItems.Add(new OrderItem
            {
                ProductBarcode = cartItem.Item.Barcode,
                ProductName = cartItem.Item.Name,
                Quantity = cartItem.Quantity,
                UnitPrice = cartItem.Item.Price,
                TotalPrice = cartItem.TotalPrice,
                Unit = cartItem.Item.BaseUnit
            });
            sb.AppendLine(cartItem.Item.Name);
            string qtyLabel = $"{cartItem.Quantity:0.###} {cartItem.Item.BaseUnit}";
            sb.AppendLine($"  {qtyLabel} x {cartItem.Item.Price:N2}".PadRight(22) + $"Rs. {cartItem.TotalPrice:N2}");
        }
        db.Orders.Add(newOrder); 
        int points = 0; if (IsLoyaltyEnabled && _currentCustomer != null) { points = (int)(BillTotal / 100m); var dbC = db.Customers.Find(_currentCustomer.Id); if (dbC != null) dbC.LoyaltyPoints += points; }
        db.SaveChanges();
        sb.AppendLine("----------------------------------"); sb.AppendLine($"SUBTOTAL:".PadRight(22) + $"Rs. {SubTotal:N2}");
        if (DiscountAmount > 0) sb.AppendLine($"DISCOUNT ({DiscountPercentage}%):".PadRight(22) + $"-Rs. {DiscountAmount:N2}");
        if (TaxAmount > 0) sb.AppendLine($"TAX ({TaxPercentage}%):".PadRight(22) + $"+Rs. {TaxAmount:N2}");
        sb.AppendLine("----------------------------------"); sb.AppendLine($"GRAND TOTAL:".PadRight(22) + $"Rs. {BillTotal:N2}"); sb.AppendLine($"CASH TENDERED:".PadRight(22) + $"Rs. {tendered:N2}"); sb.AppendLine($"CHANGE DUE:".PadRight(22) + $"Rs. {ChangeDue:N2}"); sb.AppendLine("----------------------------------"); 
        if (IsLoyaltyEnabled && _currentCustomer != null) { sb.AppendLine($"Loyalty Member: {_currentCustomer.PhoneNumber}\nPoints Earned: {points}\nTotal Points: {_currentCustomer.LoyaltyPoints + points}\n----------------------------------"); }
        sb.AppendLine("     Thank you for shopping!      ");
        ReceiptText = sb.ToString();
        IsPaymentOpen = false;
        IsReceiptOpen = true;
        CurrentBill.Clear();
        SelectedCartItem = null;
        _currentCustomer = null;
        CustomerPhone = "";
        CustomerDetails = IsLoyaltyEnabled ? "No customer selected." : "System disabled.";
        DiscountPercentage = 0;
        TaxPercentage = 0;
        RecalculateTotal();
        ScanResultMessage = "✅ Sale Complete.";
        RefreshInventory();
    }

    public bool CloseTopModal()
    {
        if (IsBatchSelectOpen) { IsBatchSelectOpen = false; return true; }
        if (IsQuantityPromptOpen) { IsQuantityPromptOpen = false; return true; }
        if (IsReceiptOpen) { CloseReceipt(); return true; }
        if (IsPaymentOpen) { IsPaymentOpen = false; return true; }
        if (IsSuspendedBillsOpen) { IsSuspendedBillsOpen = false; return true; }
        if (IsAlertsOpen) { IsAlertsOpen = false; return true; }
        if (IsFormOpen) { CloseForm(); return true; }
        if (IsConfirmClearDBOpen) { IsConfirmClearDBOpen = false; return true; }
        return false;
    }

    [RelayCommand] public void CloseReceipt() { IsReceiptOpen = false; ReceiptText = ""; }
    [RelayCommand] public void OpenNewProductForm() { ClearForm(); IsFormOpen = true; }
    [RelayCommand] public void CloseForm() { IsFormOpen = false; ClearForm(); }
    
    [RelayCommand] 
    public void EditProduct(Product product) { 
        NewBarcode = product.Barcode; NewName = product.Name; NewPrice = product.Price.ToString("0.00"); 
        NewQuantity = product.StockQuantity.ToString("0.##"); NewExpirationDate = product.ExpirationDate; 
        NewBaseUnit = product.BaseUnit; 
        IsFormOpen = true; 
    }
    [RelayCommand]
    public void CycleInventoryUnit()
    {
        if (UnitTypes.Length == 0) return;
        int idx = Array.IndexOf(UnitTypes, NewBaseUnit);
        NewBaseUnit = UnitTypes[(idx + 1) % UnitTypes.Length];
        ScanResultMessage = $"🔄 Base unit set to {NewBaseUnit}.";
    }

    public void SelectInventoryUnitIndex(int index)
    {
        if (index >= 0 && index < UnitTypes.Length)
        {
            NewBaseUnit = UnitTypes[index];
            ScanResultMessage = $"🔄 Base unit set to {NewBaseUnit}.";
        }
    }

    [RelayCommand]
    public void SaveProduct()
    {
        if (string.IsNullOrWhiteSpace(NewBarcode) ||
            string.IsNullOrWhiteSpace(NewName) ||
            !decimal.TryParse(NewPrice, out decimal price) ||
            !decimal.TryParse(NewQuantity, out decimal quantity))
        {
            ScanResultMessage = "⚠️ Please fill in Barcode, Name, Price, and Quantity.";
            return;
        }

        if (price < 0 || quantity <= 0)
        {
            ScanResultMessage = "⚠️ Price cannot be negative and Quantity must be greater than 0.";
            return;
        }

        string cleanBarcode = NewBarcode.Trim();
        using var db = new AppDbContext();

        // Check if a batch with the EXACT same Barcode, Price, and Expiration Date already exists
        var existingBatch = db.Products.FirstOrDefault(p =>
            p.Barcode == cleanBarcode &&
            p.Price == price &&
            p.ExpirationDate == NewExpirationDate);

        if (existingBatch != null)
        {
            // Same batch -> ADD the new restock quantity to existing stock!
            existingBatch.Name = NewName.Trim();
            existingBatch.BaseUnit = NewBaseUnit;
            existingBatch.StockQuantity += quantity;
            ScanResultMessage = $"✅ Added {quantity} {NewBaseUnit} to existing batch of {NewName} (Total: {existingBatch.StockQuantity}).";
        }
        else
        {
            // Different price/expiry OR brand-new product -> Create a separate batch row!
            db.Products.Add(new Product
            {
                Barcode = cleanBarcode,
                Name = NewName.Trim(),
                Price = price,
                StockQuantity = quantity,
                ExpirationDate = NewExpirationDate,
                BaseUnit = NewBaseUnit
            });
            ScanResultMessage = $"✅ Saved new batch for {NewName} at Rs. {price:N2}!";
        }

        db.SaveChanges();
        RefreshInventory();
        ClearInventoryForm();
    }
    [RelayCommand]
    public void ClearExpirationDate()
    {
        NewExpirationDate = null;
        ScanResultMessage = "📅 Expiration date set to Not Set.";
    }

    [RelayCommand]
    public void ClearInventoryForm()
    {
        NewBarcode = string.Empty;
        NewName = string.Empty;
        NewPrice = string.Empty;
        NewQuantity = string.Empty;
    }

    [RelayCommand]
    public void DeleteBatch(Product? batch)
    {
        if (batch == null) return;
        using var db = new AppDbContext();
        var target = db.Products.FirstOrDefault(p => p.Id == batch.Id);
        if (target != null)
        {
            db.Products.Remove(target);
            db.SaveChanges();
            RefreshInventory();
        }
    }

    private void ClearForm() { NewBarcode = ""; NewName = ""; NewPrice = ""; NewQuantity = ""; }

    [RelayCommand] public void DeleteProduct(Product product) { using var db = new AppDbContext(); db.Products.Remove(product); db.SaveChanges(); RefreshInventory(); }
    [RelayCommand] public void AddDirectlyToCart(Product product) => ProcessBarcode(product.Barcode);

    [RelayCommand]
    public void ExitApplication()
    {
        // SAFETY PROTOCOL: If the app is shut down while items are sitting in the checkout scanner,
        // we MUST return them to the database so the inventory numbers stay perfectly accurate!
        if (CurrentBill.Any())
        {
            using var db = new AppDbContext();
            foreach (var cartItem in CurrentBill)
            {
                var product = db.Products.Find(cartItem.Item.Id)
                    ?? db.Products.FirstOrDefault(p => p.Barcode == cartItem.Item.Barcode);
                if (product != null) product.StockQuantity += cartItem.Quantity;
            }
            db.SaveChanges();
        }
        // command to instantly close the entire program
        Environment.Exit(0);
    }

    [RelayCommand]
    public void OpenClearDbPrompt() => IsConfirmClearDBOpen = true;

    [RelayCommand]
    public void CancelClearDbPrompt() => IsConfirmClearDBOpen = false;

    // Clear DATABASE
    [RelayCommand]
    public void ConfirmClearDatabase()
    {
        try
        {
            // Close all active SQLite connections to ensure the database can be deleted
            SqliteConnection.ClearAllPools();
            GC.Collect();
            GC.WaitForPendingFinalizers();

            using (var db = new AppDbContext())
            {
                db.Database.EnsureDeleted(); // Deletes the database file
                db.Database.Migrate(); // Recreates the database with the current schema
            }

            // Clear any active cart items in memory
            CurrentBill?.Clear();
            SuspendedBills?.Clear();
            if (File.Exists("parked_bills.json")) File.Delete("parked_bills.json");

            // Reload UI lists
            RefreshInventory();
            RefreshReports();

            IsConfirmClearDBOpen = false;
            ScanResultMessage = "✅ Database cleared successfully!";
        }

        catch (Exception ex)
        {
            IsConfirmClearDBOpen = false;
            ScanResultMessage = $"❌ Failed to clear database: {ex.Message}";
        }
        { }
    }
    
    // Restore DB from a selected file
    public void RestoreDatabaseFromFile(string backupFilePath)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(backupFilePath) || !File.Exists(backupFilePath))
                return;

            // 1. Release all active SQLite file locks held by .NET
            SqliteConnection.ClearAllPools();
            GC.Collect();
            GC.WaitForPendingFinalizers();

            // remove the leftover WAL/SHM logs so they don't corrupt the restored file
            if (File.Exists("store_billing.db-wal")) File.Delete("store_billing.db-wal");
            if (File.Exists("store_billing.db-shm")) File.Delete("store_billing.db-shm");

            // 2. Overwrite the database with the backup
            File.Copy(backupFilePath, "store_billing.db", overwrite: true);

            // ensure schema is up-to-date after restoring
            using (var db = new AppDbContext())
            {
                db.Database.Migrate();
            }

            // 3. Reload the UI data
            RefreshInventory();
            RefreshReports();

            ScanResultMessage = "✅ Database restored successfully!";
        }

        catch (Exception ex)
        {
            ScanResultMessage = $"❌ Restore failed: {ex.Message}";
        }
    }
}