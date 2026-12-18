using StoreBilling.Application.DTOs;

namespace StoreBilling.Tests.Application;

public class DtoTests
{
    [Fact]
    public void ProductDto_PreservesAllFields()
    {
        var expiry = new DateTime(2027, 1, 15);
        var dto = new ProductDto(1, "123456", "Milk", 250.00m, 10m, expiry, "L");

        Assert.Equal(1, dto.Id);
        Assert.Equal("123456", dto.Barcode);
        Assert.Equal("Milk", dto.Name);
        Assert.Equal(250.00m, dto.Price);
        Assert.Equal(10m, dto.StockQuantity);
        Assert.Equal(expiry, dto.ExpirationDate);
        Assert.Equal("L", dto.BaseUnit);
    }

    [Fact]
    public void OrderDto_HoldsOrderItems()
    {
        var item = new OrderItemDto(1, 10, "123456", "Milk", 2m, 250m, 500m, "L");
        var order = new OrderDto(10, new DateTime(2026, 12, 18), 500m, 0m, 25m, 525m, [item]);

        Assert.Single(order.Items);
        Assert.Equal(525m, order.TotalAmount);
    }
}
