using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.Affiliates.Destinations;

namespace VirtualEconomyIndex.Web.Tests.Features.Affiliates.Destinations;

public sealed class AffiliateDestinationOptionsTests
{
    private static ServiceProvider Build(Dictionary<string, string?> values)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        var services = new ServiceCollection();
        services.AddAffiliateDestinations(configuration);
        return services.BuildServiceProvider();
    }

    [Fact]
    public void Binding_reads_the_affiliate_keys_and_ignores_the_others()
    {
        using var provider = Build(new()
        {
            ["Marketplaces:Sample:Slug"] = "sample",
            ["Marketplaces:Sample:WebsiteUrl"] = "https://sample.example.test/",
            ["Marketplaces:Sample:Fees:SellerFeePercent"] = "5",
            ["Marketplaces:Sample:AffiliateEnabled"] = "true",
            ["Marketplaces:Sample:AffiliateUrlTemplate"] = "{listingUrl}",
            ["Marketplaces:Sample:AffiliateAllowedHosts:0"] = "sample.example.test",
            ["Marketplaces:Other:Slug"] = "other",
        });

        var options = provider.GetRequiredService<IOptions<AffiliateDestinationOptions>>().Value;

        var sample = options.Marketplaces["Sample"];
        Assert.True(sample.AffiliateEnabled);
        Assert.Equal("{listingUrl}", sample.AffiliateUrlTemplate);
        Assert.Equal(["sample.example.test"], sample.AffiliateAllowedHosts);
        Assert.False(options.Marketplaces["Other"].AffiliateEnabled);
    }

    [Theory]
    [InlineData("https://gamble.example.test/", "gamble.example.test")]
    [InlineData("https://www.gamble.example.test/", "gamble.example.test")]
    public void Enabled_programme_for_a_blocked_advertiser_domain_fails_validation(string websiteUrl, string blockedDomain)
    {
        using var provider = Build(new()
        {
            ["Marketplaces:Gamble:WebsiteUrl"] = websiteUrl,
            ["Marketplaces:Gamble:AffiliateEnabled"] = "true",
            ["Advertising:BlockedAdvertiserDomains:" + blockedDomain] = "true",
        });

        var exception = Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<AffiliateDestinationOptions>>().Value);

        Assert.Contains("Marketplaces:Gamble:AffiliateEnabled", exception.Message);
    }

    [Fact]
    public void Blocked_allowed_host_also_fails_validation()
    {
        using var provider = Build(new()
        {
            ["Marketplaces:Sample:WebsiteUrl"] = "https://sample.example.test/",
            ["Marketplaces:Sample:AffiliateEnabled"] = "true",
            ["Marketplaces:Sample:AffiliateAllowedHosts:0"] = "gamble.example.test",
            ["Advertising:BlockedAdvertiserDomains:gamble.example.test"] = "true",
        });

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<AffiliateDestinationOptions>>().Value);
    }

    [Fact]
    public void Disabled_programme_for_a_blocked_domain_and_a_missing_list_pass()
    {
        using var disabled = Build(new()
        {
            ["Marketplaces:Gamble:WebsiteUrl"] = "https://gamble.example.test/",
            ["Advertising:BlockedAdvertiserDomains:gamble.example.test"] = "true",
        });
        using var absent = Build(new()
        {
            ["Marketplaces:Sample:WebsiteUrl"] = "https://sample.example.test/",
            ["Marketplaces:Sample:AffiliateEnabled"] = "true",
        });

        Assert.NotNull(disabled.GetRequiredService<IOptions<AffiliateDestinationOptions>>().Value);
        Assert.NotNull(absent.GetRequiredService<IOptions<AffiliateDestinationOptions>>().Value);
    }

    [Fact]
    public void Module_registers_the_builder()
    {
        var services = new ServiceCollection();
        new AffiliateDestinationsModule().Register(services, new ConfigurationBuilder().Build(), new FakeEnvironment());

        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IAffiliateDestinationBuilder));
    }

    private sealed class FakeEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Development";

        public string ApplicationName { get; set; } = "Test";

        public string ContentRootPath { get; set; } = string.Empty;

        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = null!;
    }
}
