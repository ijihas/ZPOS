// Basic behaviour of the SharedKernel Result type.
using PosSaas.SharedKernel;

namespace PosSaas.UnitTests;

public class ResultTests
{
    [Fact]
    public void Success_carries_value()
    {
        var result = Result.Success(42);

        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value);
    }

    [Fact]
    public void Failure_carries_error_and_hides_value()
    {
        var result = Result.Failure<int>(new Error("test.failed", "Failed"));

        Assert.True(result.IsFailure);
        Assert.Equal("test.failed", result.Error.Code);
        Assert.Throws<InvalidOperationException>(() => result.Value);
    }
}
