using VirtualEconomyIndex.Data.Context;

namespace VirtualEconomyIndex.Data.Tests.Context;

public sealed class SnakeCaseNamerTests
{
    [Theory]
    [InlineData("Identifier", "identifier")]
    [InlineData("ObservedAtUtc", "observed_at_utc")]
    [InlineData("observedAtUtc", "observed_at_utc")]
    [InlineData("SalesCountLast24Hours", "sales_count_last_24_hours")]
    [InlineData("SearchImpressionsLast180Days", "search_impressions_last_180_days")]
    [InlineData("ChangePercent7Days", "change_percent_7_days")]
    [InlineData("HTMLPath", "html_path")]
    [InlineData("UserID", "user_id")]
    [InlineData("MarketHashName", "market_hash_name")]
    [InlineData("already_snake_case", "already_snake_case")]
    [InlineData("Item", "item")]
    [InlineData("Some Name-With_Separators", "some_name_with_separators")]
    [InlineData("_Leading", "leading")]
    public void Converts_to_snake_case(string name, string expected)
    {
        Assert.Equal(expected, SnakeCaseNamer.ToSnakeCase(name));
    }

    [Fact]
    public void Converting_twice_changes_nothing()
    {
        var once = SnakeCaseNamer.ToSnakeCase("SalesCountLast24Hours");

        Assert.Equal(once, SnakeCaseNamer.ToSnakeCase(once));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("___")]
    public void Rejects_a_name_without_letters_or_digits(string name)
    {
        Assert.ThrowsAny<ArgumentException>(() => SnakeCaseNamer.ToSnakeCase(name));
    }
}
