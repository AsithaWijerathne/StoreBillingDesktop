using CommunityToolkit.Mvvm.ComponentModel;

namespace StoreBillingDesktop.Models;

// We inherit from ObservableObject so the UI listens to changes
public partial class CartItem : ObservableObject
{
    public Product Item { get; set; } = null!;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TotalPrice))] // updates the total price text!
    private decimal _quantity;

    public decimal TotalPrice => Item.Price * Quantity;

    [ObservableProperty]
    private string _displayUnit = "";

    [ObservableProperty]
    private string _selectedUnit = "";

    public CartItem() {}

    public CartItem(Product item, decimal quantity, string displayUnit, string? selectedUnit = null)
    {
        Item = item;
        Quantity = quantity;
        DisplayUnit = displayUnit;
        SelectedUnit = string.IsNullOrWhiteSpace(selectedUnit) ? item.BaseUnit : selectedUnit;
    }

    public string GetEffectiveUnit() =>
        !string.IsNullOrWhiteSpace(SelectedUnit) ? SelectedUnit : Item.BaseUnit;

    public void RefreshDisplayUnit(string? targetUnit = null)
    {
        string baseUnit = Item.BaseUnit;
        string unit = string.IsNullOrWhiteSpace(targetUnit) ? GetEffectiveUnit() : targetUnit;

        if (baseUnit == "Kg" && unit == "g")
        {
            SelectedUnit = "g";
            DisplayUnit = $"{Quantity * 1000m:0.###} g";
        }
        else if (baseUnit == "L" && unit == "ml")
        {
            SelectedUnit = "ml";
            DisplayUnit = $"{Quantity * 1000m:0.###} ml";
        }
        else
        {
            SelectedUnit = baseUnit;
            DisplayUnit = $"{Quantity:0.###} {baseUnit}";
        }
    }

    public bool TryToggleUnit()
    {
        string current = GetEffectiveUnit();
        string? next = Item.BaseUnit switch
        {
            "Kg" => current == "Kg" ? "g" : "Kg",
            "L" => current == "L" ? "ml" : "L",
            _ => null
        };

        if (next == null) return false;
        RefreshDisplayUnit(next);
        return true;
    }
}