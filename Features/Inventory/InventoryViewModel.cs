using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StoreBilling.Application.Abstractions;
using StoreBilling.Application.DTOs;
using StoreBilling.Application.UseCases.Inventory;
using StoreBillingDesktop.Models;
using StoreBillingDesktop.Shared.Services;

namespace StoreBillingDesktop.Features.Inventory;

/// <summary>
/// Feature ViewModel for inventory batch management and restock form/modal.
/// </summary>
public sealed partial class InventoryViewModel(
    IProductRepository productRepository,
    SaveProductBatchUseCase saveProductBatch) : ViewModelBase
{
    public ObservableCollection<Product> InventoryList { get; } = new();

    public string[] UnitTypes { get; } = ["Unit", "Kg", "L"];

    [ObservableProperty]
    private string _newBarcode = string.Empty;

    [ObservableProperty]
    private string _newName = string.Empty;

    [ObservableProperty]
    private string _newPrice = string.Empty;

    [ObservableProperty]
    private string _newQuantity = string.Empty;

    [ObservableProperty]
    private DateTime? _newExpirationDate;

    [ObservableProperty]
    private string _newBaseUnit = "Unit";

    [ObservableProperty]
    private string _scanResultMessage = string.Empty;

    [ObservableProperty]
    private bool _isFormOpen;

    public event Action? InventoryChanged;

    [RelayCommand]
    public async Task RefreshAsync()
    {
        var items = await productRepository.GetAllAsync();
        InventoryList.Clear();
        foreach (var item in items)
        {
            InventoryList.Add(new Product
            {
                Id = item.Id,
                Barcode = item.Barcode,
                Name = item.Name,
                Price = item.Price,
                StockQuantity = item.StockQuantity,
                ExpirationDate = item.ExpirationDate,
                BaseUnit = item.BaseUnit
            });
        }
    }

    [RelayCommand]
    public void OpenNewProductForm()
    {
        ClearInventoryForm();
        NewExpirationDate = null;
        NewBaseUnit = "Unit";
        IsFormOpen = true;
    }

    [RelayCommand]
    public void CloseForm() => IsFormOpen = false;

    public void EditProduct(Product product)
    {
        NewBarcode = product.Barcode;
        NewName = product.Name;
        NewPrice = product.Price.ToString("0.00");
        NewQuantity = product.StockQuantity.ToString("0.###");
        NewExpirationDate = product.ExpirationDate;
        NewBaseUnit = product.BaseUnit;
        IsFormOpen = true;
    }

    [RelayCommand]
    public void CycleInventoryUnit()
    {
        var idx = Array.IndexOf(UnitTypes, NewBaseUnit);
        NewBaseUnit = UnitTypes[(idx + 1) % UnitTypes.Length];
        ScanResultMessage = $"🔄 Base Unit switched to {NewBaseUnit}.";
    }

    public void SelectInventoryUnitIndex(int index)
    {
        if (index >= 0 && index < UnitTypes.Length)
        {
            NewBaseUnit = UnitTypes[index];
            ScanResultMessage = $"🔄 Base Unit set to {NewBaseUnit}.";
        }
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
    public async Task SaveProductAsync()
    {
        if (string.IsNullOrWhiteSpace(NewBarcode) ||
            string.IsNullOrWhiteSpace(NewName) ||
            !decimal.TryParse(NewPrice, out var price) ||
            !decimal.TryParse(NewQuantity, out var quantity))
        {
            ScanResultMessage = "⚠️ Please fill in Barcode, Name, Price, and Quantity.";
            return;
        }

        var result = await saveProductBatch.ExecuteAsync(
            new SaveProductRequestDto(NewBarcode, NewName, price, quantity, NewExpirationDate, NewBaseUnit));

        if (result.IsFailure)
        {
            ScanResultMessage = $"⚠️ {result.Error.Message}";
            return;
        }

        ScanResultMessage = result.Value.MergedIntoExistingBatch
            ? $"✅ Added {quantity} {NewBaseUnit} to existing batch of {result.Value.Batch.Name} (Total: {result.Value.Batch.StockQuantity})."
            : $"✅ Saved new batch for {result.Value.Batch.Name} at Rs. {price:N2}!";

        ClearInventoryForm();
        await RefreshAsync();
        InventoryChanged?.Invoke();
    }

    [RelayCommand]
    public async Task DeleteBatchAsync(Product? batch)
    {
        if (batch is null) return;
        await productRepository.DeleteBatchAsync(batch.Id);
        await RefreshAsync();
        InventoryChanged?.Invoke();
    }
}
