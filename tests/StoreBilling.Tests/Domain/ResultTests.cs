using StoreBilling.Domain.Common;

namespace StoreBilling.Tests.Domain;

public class ResultTests
{
    [Fact]
    public void Success_SetsIsSuccessAndNoneError()
    {
        var result = Result.Success();

        Assert.True(result.IsSuccess);
        Assert.False(result.IsFailure);
        Assert.Equal(Error.None, result.Error);
    }

    [Fact]
    public void Failure_SetsIsFailureAndError()
    {
        var error = Error.Validation("Product.InvalidPrice", "Price must be positive.");
        var result = Result.Failure(error);

        Assert.False(result.IsSuccess);
        Assert.True(result.IsFailure);
        Assert.Equal(error, result.Error);
    }

    [Fact]
    public void GenericSuccess_ReturnsValue()
    {
        var result = Result.Success(42);

        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value);
    }

    [Fact]
    public void GenericFailure_AccessingValueThrows()
    {
        var result = Result.Failure<int>(Error.NotFound("Order.NotFound", "Order not found."));

        Assert.Throws<InvalidOperationException>(() => result.Value);
    }
}
