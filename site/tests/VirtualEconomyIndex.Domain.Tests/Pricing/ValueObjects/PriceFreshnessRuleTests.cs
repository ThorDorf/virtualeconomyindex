using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Domain.Tests.Pricing;

public sealed class PriceFreshnessRuleTests
{
    private static readonly PriceFreshnessRule Rule = new(TimeSpan.FromHours(6), TimeSpan.FromHours(72));
    private static readonly DateTime NowUtc = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(5, PriceFreshness.Current)]
    [InlineData(6, PriceFreshness.Current)]
    [InlineData(7, PriceFreshness.Stale)]
    [InlineData(72, PriceFreshness.Stale)]
    [InlineData(73, PriceFreshness.Expired)]
    public void Classify_uses_the_age_in_hours(int ageInHours, PriceFreshness expected) =>
        Assert.Equal(expected, Rule.Classify(NowUtc.AddHours(-ageInHours), NowUtc));

    [Fact]
    public void A_time_in_the_future_is_current() =>
        Assert.Equal(PriceFreshness.Current, Rule.Classify(NowUtc.AddMinutes(1), NowUtc));
}
