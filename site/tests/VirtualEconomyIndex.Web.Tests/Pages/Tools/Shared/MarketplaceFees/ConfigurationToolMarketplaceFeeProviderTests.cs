using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Calculators.MarketplaceProfit;
using VirtualEconomyIndex.Web.Pages.Tools.Shared.MarketplaceFees;

namespace VirtualEconomyIndex.Web.Tests.Pages.Tools;

public sealed class ConfigurationToolMarketplaceFeeProviderTests
{
    private static ConfigurationToolMarketplaceFeeProvider Build(params (string Key, string? Value)[] values) =>
        new(new ConfigurationBuilder().AddInMemoryCollection(values.Select(pair => new KeyValuePair<string, string?>(pair.Key, pair.Value))).Build());

    [Fact]
    public void Two_marketplaces_are_sorted_by_name()
    {
        var provider = Build(
            ("Marketplaces:Zeta:Name", "Zeta Market"), ("Marketplaces:Zeta:Slug", "zeta"), ("Marketplaces:Zeta:Fees:SellerFeePercent", "8"),
            ("Marketplaces:Alpha:Name", "Alpha Market"), ("Marketplaces:Alpha:Slug", "alpha"),
            ("Marketplaces:Alpha:Fees:SellerFeePercent", "2.5"), ("Marketplaces:Alpha:Fees:BuyerFeePercent", "1.5"),
            ("Marketplaces:Alpha:Fees:DepositFeePercent", "0.5"), ("Marketplaces:Alpha:Fees:WithdrawalFeePercent", "3"),
            ("Marketplaces:Alpha:Fees:VerifiedOnDate", "2026-12-01"), ("Marketplaces:Alpha:Fees:SourceUrl", "https://example.com/fees"));

        var all = provider.GetAll();

        Assert.Equal(["Alpha Market", "Zeta Market"], all.Select(fee => fee.Name));
        var alpha = all[0];
        Assert.Equal("Alpha", alpha.ConfigurationName);
        Assert.Equal("alpha", alpha.Slug);
        Assert.Equal(new MarketplaceFeeSchedule(MarketplaceFeeModel.Percentage, 1.5m, 2.5m, 0.5m, 3m), alpha.Schedule);
        Assert.Equal(new DateOnly(2026, 12, 1), alpha.VerifiedOn);
        Assert.Equal("https://example.com/fees", alpha.SourceUrl);
        Assert.True(alpha.IsConfirmed);
        Assert.Null(all[1].Schedule.BuyerFeePercent);
        Assert.Null(all[1].Schedule.SellerFeePercent);
        Assert.Equal("alpha", provider.FindBySlug("ALPHA")?.Slug);
        Assert.Null(provider.FindBySlug("missing"));
    }

    [Fact]
    public void A_display_switch_that_is_off_hides_the_marketplace()
    {
        var provider = Build(
            ("Marketplaces:Alpha:Name", "Alpha"), ("Marketplaces:Alpha:Slug", "alpha"),
            ("Marketplaces:Beta:Name", "Beta"), ("Marketplaces:Beta:Slug", "beta"),
            ("Connectors:Beta:DisplayEnabled", "false"), ("Connectors:Alpha:DisplayEnabled", "true"));

        Assert.Equal(["Alpha"], provider.GetAll().Select(fee => fee.Name));
        Assert.Null(provider.FindBySlug("beta"));
    }

    [Fact]
    public void A_marketplace_without_a_slug_is_skipped()
    {
        var provider = Build(("Marketplaces:Alpha:Name", "Alpha"), ("Marketplaces:Alpha:Slug", " "));

        Assert.Empty(provider.GetAll());
    }

    [Fact]
    public void The_steam_exact_fee_model_is_read_and_the_default_is_percentage()
    {
        var provider = Build(
            ("Marketplaces:Steam:Name", "Steam"), ("Marketplaces:Steam:Slug", "steam"), ("Marketplaces:Steam:Fees:FeeModel", "SteamExact"),
            ("Marketplaces:Other:Name", "Other"), ("Marketplaces:Other:Slug", "other"));

        Assert.Equal(MarketplaceFeeModel.SteamExact, provider.FindBySlug("steam")!.Schedule.FeeModel);
        Assert.Equal(MarketplaceFeeModel.Percentage, provider.FindBySlug("other")!.Schedule.FeeModel);
    }

    [Theory]
    [InlineData(null, "https://example.com/fees")]
    [InlineData("2026-12-01", null)]
    [InlineData(null, null)]
    public void A_missing_date_or_source_means_the_fee_is_not_confirmed(string? verifiedOnDate, string? sourceUrl)
    {
        var provider = Build(
            ("Marketplaces:Alpha:Name", "Alpha"), ("Marketplaces:Alpha:Slug", "alpha"),
            ("Marketplaces:Alpha:Fees:VerifiedOnDate", verifiedOnDate), ("Marketplaces:Alpha:Fees:SourceUrl", sourceUrl));

        Assert.False(provider.FindBySlug("alpha")!.IsConfirmed);
    }

    [Theory]
    [InlineData("SellerFeePercent", "eight")]
    [InlineData("BuyerFeePercent", "100")]
    [InlineData("DepositFeePercent", "150")]
    [InlineData("WithdrawalFeePercent", "-1")]
    public void An_invalid_percentage_throws_and_names_the_key(string keyName, string value)
    {
        var provider = Build(
            ("Marketplaces:Alpha:Name", "Alpha"), ("Marketplaces:Alpha:Slug", "alpha"), ($"Marketplaces:Alpha:Fees:{keyName}", value));

        var exception = Assert.Throws<OptionsValidationException>(provider.GetAll);

        Assert.Contains($"Marketplaces:Alpha:Fees:{keyName}", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void An_invalid_fee_model_or_date_throws_and_names_the_key()
    {
        var badModel = Build(("Marketplaces:Alpha:Slug", "alpha"), ("Marketplaces:Alpha:Fees:FeeModel", "Tiered"));
        var badDate = Build(("Marketplaces:Alpha:Slug", "alpha"), ("Marketplaces:Alpha:Fees:VerifiedOnDate", "01/12/2026"));

        Assert.Contains("Marketplaces:Alpha:Fees:FeeModel", Assert.Throws<OptionsValidationException>(badModel.GetAll).Message, StringComparison.Ordinal);
        Assert.Contains("Marketplaces:Alpha:Fees:VerifiedOnDate", Assert.Throws<OptionsValidationException>(badDate.GetAll).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void The_provider_reads_configuration_on_every_call()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Marketplaces:Alpha:Slug"] = "alpha",
            ["Marketplaces:Alpha:Fees:SellerFeePercent"] = "2",
            ["Marketplaces:Alpha:Fees:VerifiedOnDate"] = "2026-12-01",
            ["Marketplaces:Alpha:Fees:SourceUrl"] = "https://example.com/fees",
        }).Build();
        var provider = new ConfigurationToolMarketplaceFeeProvider(configuration);

        Assert.Equal(2m, provider.FindBySlug("alpha")!.Schedule.SellerFeePercent);
        configuration["Marketplaces:Alpha:Fees:SellerFeePercent"] = "3";
        Assert.Equal(3m, provider.FindBySlug("alpha")!.Schedule.SellerFeePercent);
    }

    [Fact]
    public void The_module_registers_the_provider_as_a_singleton()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().Build();
        services.AddSingleton<IConfiguration>(configuration);

        new ToolMarketplaceFeesModule().Register(services, configuration, new TestEnvironment());

        var descriptor = Assert.Single(services, service => service.ServiceType == typeof(IToolMarketplaceFeeProvider));
        Assert.Equal(ServiceLifetime.Singleton, descriptor.Lifetime);
        using var provider = services.BuildServiceProvider();
        Assert.IsType<ConfigurationToolMarketplaceFeeProvider>(provider.GetRequiredService<IToolMarketplaceFeeProvider>());
    }

    private sealed class TestEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Test";

        public string ApplicationName { get; set; } = "Test";

        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;

        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = new Microsoft.Extensions.FileProviders.NullFileProvider();
    }
}
