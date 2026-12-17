using VirtualEconomyIndex.Web.Seo.Patterns;

namespace VirtualEconomyIndex.Web.Tests.Seo.Patterns;

public sealed class ImageAlternativeTextBuilderTests
{
    private readonly IImageAlternativeTextBuilder builder = PatternBuilderFactory.CreateImage();

    [Fact]
    public void ItemImage() =>
        Assert.Equal("AK-47 | Redline skin for Counter-Strike 2", builder.ForItem("AK-47 | Redline", "Counter-Strike 2"));

    [Fact]
    public void ItemImageOfAVariantAddsTheVariant() =>
        Assert.Equal(
            "AK-47 | Redline skin for Counter-Strike 2, Field-Tested",
            builder.ForItem("AK-47 | Redline", "Counter-Strike 2", "Field-Tested"));

    [Fact]
    public void CaseImage() =>
        Assert.Equal("Revolution Case for Counter-Strike 2", builder.ForCase("Revolution Case", "Counter-Strike 2"));

    [Theory]
    [InlineData("12.34", "risen", "12.3")]
    [InlineData("-5.06", "fallen", "5.1")]
    [InlineData("0", "risen", "0.0")]
    public void SparklineNamesTheDirectionAndTheAbsoluteChange(string change, string direction, string amount) =>
        Assert.Equal(
            $"AK-47 | Redline price over the last 30 days: {direction} {amount} percent",
            builder.ForSparkline("AK-47 | Redline", decimal.Parse(change, System.Globalization.CultureInfo.InvariantCulture)));

    [Fact]
    public void ChartNamesTheSubjectAndBothDates() =>
        Assert.Equal(
            "AK-47 | Redline price history from 16 Nov 2026 to 16 Dec 2026",
            builder.ForChart("AK-47 | Redline", new DateOnly(2026, 11, 16), new DateOnly(2026, 12, 16)));

    [Fact]
    public void MarketplaceLogoIsTheNameOnly() => Assert.Equal("Skinport", builder.ForMarketplaceLogo("Skinport"));

    [Fact]
    public void DecorativeIconHasEmptyAlternativeText() => Assert.Equal(string.Empty, builder.ForDecorativeIcon());
}
