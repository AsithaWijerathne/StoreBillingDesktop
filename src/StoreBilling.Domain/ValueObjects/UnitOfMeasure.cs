namespace StoreBilling.Domain.ValueObjects;

/// <summary>
/// Encapsulates unit-of-measure conversions between base units (Unit, Kg, L) and display sub-units (g, ml).
/// </summary>
public static class UnitOfMeasure
{
    public const string Unit = "Unit";
    public const string Kilogram = "Kg";
    public const string Gram = "g";
    public const string Liter = "L";
    public const string Milliliter = "ml";

    public static IReadOnlyList<string> GetAvailableDisplayUnits(string baseUnit) => baseUnit switch
    {
        Kilogram => [Kilogram, Gram],
        Liter => [Liter, Milliliter],
        _ => [Unit]
    };

    public static decimal ToBaseQuantity(decimal inputQuantity, string selectedUnit)
        => selectedUnit is Gram or Milliliter
            ? inputQuantity / 1000m
            : inputQuantity;

    public static decimal ToDisplayQuantity(decimal baseQuantity, string displayUnit)
        => displayUnit is Gram or Milliliter
            ? baseQuantity * 1000m
            : baseQuantity;
}
