using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Fees;
using VirtualEconomyIndex.Domain.Calculators.MarketplaceProfit;

namespace VirtualEconomyIndex.Data.Tests.Fees;

public sealed class ConfigurationMarketplaceFeeScheduleProviderTests
{
    private static IConfiguration Configure(params (string Key, string? Value)[] values)
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(values.Select(pair => new KeyValuePair<string, string?>(pair.Key, pair.Value)))
            .Build();
    }

    private static IConfiguration Confirmed(params (string Key, string? Value)[] values) => Configure(
        [
            ("Marketplaces:Example:Fees:VerifiedOnDate", "2026-12-01"),
            ("Marketplaces:Example:Fees:SourceUrl", "https://example.test/fees"),
            .. values,
        ]);

    private static IMarketplaceFeeScheduleProvider CreateProvider(IConfiguration configuration)
    {
        return new ServiceCollection()
            .AddSingleton(configuration)
            .AddMarketplaceFees()
            .BuildServiceProvider()
            .GetRequiredService<IMarketplaceFeeScheduleProvider>();
    }

    [Fact]
    public void ValuesAreRead()
    {
        IMarketplaceFeeScheduleProvider provider = CreateProvider(Configure(
            ("Marketplaces:Example:Fees:BuyerFeePercent", "2.5"),
            ("Marketplaces:Example:Fees:SellerFeePercent", "6"),
            ("Marketplaces:Example:Fees:DepositFeePercent", "1"),
            ("Marketplaces:Example:Fees:WithdrawalFeePercent", "3"),
            ("Marketplaces:Example:Fees:VerifiedOnDate", "2026-12-01"),
            ("Marketplaces:Example:Fees:SourceUrl", "https://example.test/fees")));

        MarketplaceFeeSettings settings = provider.Get("Example");

        Assert.Equal("Example", settings.ConnectorName);
        Assert.Equal(MarketplaceFeeModel.Percentage, settings.Schedule.FeeModel);
        Assert.Equal(2.5m, settings.Schedule.BuyerFeePercent);
        Assert.Equal(6m, settings.Schedule.SellerFeePercent);
        Assert.Equal(1m, settings.Schedule.DepositFeePercent);
        Assert.Equal(3m, settings.Schedule.WithdrawalFeePercent);
        Assert.Equal(new DateOnly(2026, 12, 1), settings.VerifiedOn);
        Assert.Equal("https://example.test/fees", settings.SourceUrl);
        Assert.True(settings.IsConfirmed);
    }

    [Fact]
    public void MissingSectionGivesNoFeesAndIsUnconfirmed()
    {
        MarketplaceFeeSettings settings = CreateProvider(Configure()).Get("Unknown");

        Assert.Equal(MarketplaceFeeModel.Percentage, settings.Schedule.FeeModel);
        Assert.Null(settings.Schedule.BuyerFeePercent);
        Assert.Null(settings.Schedule.SellerFeePercent);
        Assert.Null(settings.Schedule.DepositFeePercent);
        Assert.Null(settings.Schedule.WithdrawalFeePercent);
        Assert.Null(settings.VerifiedOn);
        Assert.Null(settings.SourceUrl);
        Assert.False(settings.IsConfirmed);
    }

    [Fact]
    public void AnEmptyFeeOfAConfirmedMarketplaceIsUnknownAndZeroIsZero()
    {
        MarketplaceFeeSchedule schedule = CreateProvider(Confirmed(
            ("Marketplaces:Example:Fees:BuyerFeePercent", "0"),
            ("Marketplaces:Example:Fees:DepositFeePercent", ""))).Get("Example").Schedule;

        Assert.Equal(0m, schedule.BuyerFeePercent);
        Assert.Null(schedule.DepositFeePercent);
        Assert.Null(schedule.SellerFeePercent);
    }

    [Theory]
    [InlineData("Marketplaces:Example:Fees:VerifiedOnDate", "2026-12-01")]
    [InlineData("Marketplaces:Example:Fees:SourceUrl", "https://example.test/fees")]
    public void AFeeWithoutBothDateAndSourceIsUnknown(string key, string value)
    {
        MarketplaceFeeSettings settings = CreateProvider(Configure((key, value), ("Marketplaces:Example:Fees:SellerFeePercent", "8"))).Get("Example");

        Assert.Null(settings.Schedule.SellerFeePercent);
    }

    [Fact]
    public void ConfirmedNeedsBothDateAndSource()
    {
        IMarketplaceFeeScheduleProvider provider = CreateProvider(Configure(
            ("Marketplaces:DateOnly:Fees:VerifiedOnDate", "2026-12-01"),
            ("Marketplaces:SourceOnly:Fees:SourceUrl", "https://example.test/fees")));

        Assert.False(provider.Get("DateOnly").IsConfirmed);
        Assert.False(provider.Get("SourceOnly").IsConfirmed);
    }

    [Fact]
    public void SteamExactFeeModelIsRead()
    {
        MarketplaceFeeSettings settings = CreateProvider(Configure(("Marketplaces:Steam:Fees:FeeModel", "SteamExact"))).Get("Steam");

        Assert.Equal(MarketplaceFeeModel.SteamExact, settings.Schedule.FeeModel);
    }

    [Theory]
    [InlineData("BuyerFeePercent", "100")]
    [InlineData("SellerFeePercent", "eight")]
    [InlineData("DepositFeePercent", "-1")]
    [InlineData("WithdrawalFeePercent", "100.5")]
    [InlineData("FeeModel", "Flat")]
    [InlineData("VerifiedOnDate", "yesterday")]
    public void InvalidValueThrowsAndNamesTheKey(string key, string value)
    {
        IMarketplaceFeeScheduleProvider provider = CreateProvider(Configure(($"Marketplaces:Example:Fees:{key}", value)));

        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => provider.Get("Example"));

        Assert.Contains($"Marketplaces:Example:Fees:{key}", exception.Message);
    }

    [Fact]
    public void ANoteIsReadBesideAnUnknownNumber()
    {
        IConfiguration configuration = Confirmed();
        configuration["Marketplaces:Example:Fees:SellerFeeNote"] = " 8%, 6% on high-value items ";
        configuration["Marketplaces:Example:Fees:BuyerFeeNote"] = " ";

        MarketplaceFeeSettings settings = CreateProvider(configuration).Get("Example");

        Assert.Equal(new MarketplaceFeeNotes("8%, 6% on high-value items", null, null, null), settings.Notes);
        Assert.Null(settings.Schedule.SellerFeePercent);
    }

    [Fact]
    public void EachNoteIsReadFromItsOwnKeyAndLeavesTheNumberAlone()
    {
        IConfiguration configuration = Confirmed();
        configuration["Marketplaces:Example:Fees:SellerFeePercent"] = "8";
        configuration["Marketplaces:Example:Fees:SellerFeeNote"] = "seller";
        configuration["Marketplaces:Example:Fees:BuyerFeeNote"] = "buyer";
        configuration["Marketplaces:Example:Fees:DepositFeeNote"] = "deposit";
        configuration["Marketplaces:Example:Fees:WithdrawalFeeNote"] = "withdrawal";

        MarketplaceFeeSettings settings = CreateProvider(configuration).Get("Example");

        Assert.Equal(new MarketplaceFeeNotes("seller", "buyer", "deposit", "withdrawal"), settings.Notes);
        Assert.Equal(8m, settings.Schedule.SellerFeePercent);
    }

    [Fact]
    public void ANoteWithoutACheckDateDoesNotCount()
    {
        IMarketplaceFeeScheduleProvider provider = CreateProvider(Configure(("Marketplaces:Example:Fees:SellerFeeNote", "8%")));

        Assert.Equal(MarketplaceFeeNotes.None, provider.Get("Example").Notes);
    }

    [Fact]
    public void ChangedConfigurationIsReadOnTheNextCall()
    {
        IConfiguration configuration = Confirmed();
        IMarketplaceFeeScheduleProvider provider = CreateProvider(configuration);

        Assert.Null(provider.Get("Example").Schedule.SellerFeePercent);
        configuration["Marketplaces:Example:Fees:SellerFeePercent"] = "8";

        Assert.Equal(8m, provider.Get("Example").Schedule.SellerFeePercent);
    }

    [Fact]
    public void GetAllListsEveryConfiguredMarketplaceByName()
    {
        IMarketplaceFeeScheduleProvider provider = CreateProvider(Configure(
            ("Marketplaces:Waxpeer:Fees:SellerFeePercent", "6"),
            ("Marketplaces:Skinport:Fees:SellerFeePercent", "8")));

        Assert.Equal(["Skinport", "Waxpeer"], provider.GetAll().Select(settings => settings.ConnectorName));
    }

    [Fact]
    public void ModuleRegistersTheProvider()
    {
        var services = new ServiceCollection();
        services.AddSingleton(Configure());

        new MarketplaceFeesModule().Register(services, Configure(), null!);

        Assert.NotNull(services.BuildServiceProvider().GetService<IMarketplaceFeeScheduleProvider>());
    }
}
