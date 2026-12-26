using VirtualEconomyIndex.Web.Pages.Games.CurrencyExchange;
using Xunit;

namespace VirtualEconomyIndex.Web.Tests.Pages.Games.CurrencyExchange;

/// <summary>The amounts the currency exchange prints; <c>currency-exchange.js</c> rounds the same way.</summary>
public sealed class CurrencyExchangeAmountTests
{
    [Theory]
    [InlineData("0", "0")]
    [InlineData("1", "1")]
    [InlineData("229.654", "229.65")]
    [InlineData("301095.4", "301,095")]
    [InlineData("0.69123", "0.691")]
    [InlineData("0.0431", "0.0431")]
    [InlineData("0.000762776", "0.000763")]
    public void AnAmountKeepsTheFiguresThatMatter(string amount, string expected) =>
        Assert.Equal(expected, CurrencyExchangeBuilder.FormatAmount(decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture)));
}
