using StoreBilling.Domain.ValueObjects;

namespace StoreBilling.Tests.Domain;

public class UnitOfMeasureTests
{
    [Theory]
    [InlineData(500, "g", 0.5)]
    [InlineData(250, "ml", 0.25)]
    [InlineData(3, "Kg", 3)]
    [InlineData(2, "Unit", 2)]
    public void ToBaseQuantity_ConvertsSubUnitsCorrectly(decimal input, string unit, decimal expected)
    {
        var actual = UnitOfMeasure.ToBaseQuantity(input, unit);

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void GetAvailableDisplayUnits_ReturnsExpectedOptions()
    {
        Assert.Equal(["Kg", "g"], UnitOfMeasure.GetAvailableDisplayUnits("Kg"));
        Assert.Equal(["L", "ml"], UnitOfMeasure.GetAvailableDisplayUnits("L"));
        Assert.Equal(["Unit"], UnitOfMeasure.GetAvailableDisplayUnits("Unit"));
    }
}
