using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Tests.Seo.StructuredData.Core;

public sealed class JsonLdFormatsTests
{
    [Fact]
    public void Money_has_two_decimals_and_no_thousands_separator()
    {
        Assert.Equal("1234.50", JsonLdFormats.Money(1234.5m));
        Assert.Equal("0.00", JsonLdFormats.Money(0m));
        Assert.Equal("1000000.07", JsonLdFormats.Money(1000000.07m));
    }

    [Fact]
    public void Instant_is_utc_without_fractions()
    {
        Assert.Equal("2027-03-14T00:10:00Z", JsonLdFormats.Instant(new DateTime(2027, 3, 14, 0, 10, 0, 123, DateTimeKind.Utc)));
    }

    [Fact]
    public void Date_is_year_month_day()
    {
        Assert.Equal("2027-03-04", JsonLdFormats.Date(new DateOnly(2027, 3, 4)));
    }
}
