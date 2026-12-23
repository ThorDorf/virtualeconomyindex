using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Pages.Account.Watchlist;

namespace VirtualEconomyIndex.Web.Tests.Pages.Account.Watchlist;

public sealed class WatchlistUnitTests
{
    [Theory]
    [InlineData("/cs2/items/ak-47-redline/", true)]
    [InlineData("/cs2/items/ak-47-redline/stattrak-field-tested/", true)]
    [InlineData("/osrs/items/abyssal-whip/", true)]
    [InlineData("/cs2/cases/kilowatt-case/", true)]
    [InlineData("/cs2/cases/", false)]
    [InlineData("/cs2/cases/kilowatt-case/extra/", false)]
    [InlineData("/cs2/rifles/ak-47/", false)]
    [InlineData("/cs2/items/ak-47-redline", false)]
    [InlineData("/cs2/items/\"><script>/", false)]
    [InlineData("https://example.com/cs2/items/a/", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Only_items_versions_and_cases_can_be_watched(string? path, bool expected) =>
        Assert.Equal(expected, WatchedAddress.IsValid(path));

    [Theory]
    [InlineData("$0.00", "$", 2, "")]
    [InlineData("0 gp", "", 0, " gp")]
    [InlineData("0.00 chaos", "", 2, " chaos")]
    public void The_line_prints_values_as_the_formatter_does(string zero, string prefix, int decimals, string suffix) =>
        Assert.Equal(new StageNumberFormat(prefix, decimals, suffix), WatchlistViewBuilder.FormatOf(zero));

    [Theory]
    [InlineData("/cs2/items/gone-forever/", "Gone forever")]
    [InlineData("/cs2/items/ak-47-redline/stattrak-field-tested/", "Ak 47 redline, stattrak field tested")]
    [InlineData("/cs2/cases/kilowatt-case/", "Kilowatt case")]
    public void An_item_without_a_page_is_named_by_its_address(string path, string expected) =>
        Assert.Equal(expected, WatchlistViewBuilder.NameFromAddress(path));
}
