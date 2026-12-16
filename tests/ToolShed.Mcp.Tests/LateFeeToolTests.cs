using ModelContextProtocol;
using ToolShed.Mcp.Tools;

namespace ToolShed.Mcp.Tests;

public class LateFeeToolTests
{
    [Theory]
    [InlineData("2026-12-15", 0, 0)]
    [InlineData("2026-12-16", 1, 0)]
    [InlineData("2026-12-17", 2, 5)]
    [InlineData("2026-12-30", 15, 50)]
    public void Calculates_fee_using_rent_20(string returnedOn, int expectedDaysLate, decimal expectedFee)
    {
        var result = LateFeeTools.CalculateLateFee("2026-12-15", returnedOn);

        Assert.Equal(expectedDaysLate, result.DaysLate);
        Assert.Equal(expectedFee, result.Fee);
    }

    [Fact]
    public void Rejects_invalid_date_with_actionable_message()
    {
        var exception = Assert.Throws<McpException>(() => LateFeeTools.CalculateLateFee("15.12.2026", "2026-12-16"));

        Assert.Contains("RRRR-MM-DD", exception.Message);
    }
}

