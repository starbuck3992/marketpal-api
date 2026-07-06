using FluentAssertions;
using MarketPal.Application.DataImport.Commands.ImportBulkStockQuotes;

namespace MarketPal.Application.Tests.Investors;

public class ComputeSharesOutstandingTests
{
    // xunit attributes can't carry decimal literals — params are double, cast inside.
    [Theory]
    [InlineData(3_000_000_000_000d, 200d, 15_000_000_000d)] // AAPL-like: $3T / $200 = 15B shares
    [InlineData(1_000_000d, 0.5d, 2_000_000d)]              // small cap, fractional price
    public void PlausibleInputs_ComputeShares(double marketCap, double price, double expected)
    {
        ImportBulkStockQuotesHandler.ComputeSharesOutstanding((decimal)marketCap, (decimal)price)
            .Should().Be((decimal)expected);
    }

    [Theory]
    [InlineData(0d, 200d)]                    // no market cap
    [InlineData(1_000_000d, 0d)]              // no price
    [InlineData(1_000_000_000_000d, 0.0001d)] // penny-stock garbage → 1e16 shares → overflowed numeric(18,4)
    public void ImplausibleInputs_ReturnNull(double marketCap, double price)
    {
        ImportBulkStockQuotesHandler.ComputeSharesOutstanding((decimal)marketCap, (decimal)price)
            .Should().BeNull();
    }
}
