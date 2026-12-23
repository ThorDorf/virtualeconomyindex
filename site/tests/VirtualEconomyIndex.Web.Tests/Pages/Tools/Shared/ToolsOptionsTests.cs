using System.Resources;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Tests.Pages.Tools;

public sealed class ToolsOptionsTests
{
    private static readonly string ConfigurationFilePath = Path.Combine(AppContext.BaseDirectory, "Configuration", "Web.Tools.json");

    [Fact]
    public void The_fragment_holds_the_fees_and_the_items_of_the_strip()
    {
        using var provider = BuildProvider(new ConfigurationBuilder().AddJsonFile(ConfigurationFilePath).Build());

        var fee = provider.GetRequiredService<IOptions<SteamMarketFeeOptions>>().Value;
        var tools = provider.GetRequiredService<IOptions<ToolsOptions>>().Value;

        Assert.Equal(5m, fee.SteamFeePercent);
        Assert.Equal(10m, fee.PublisherFeePercent);
        Assert.Equal(ToolsOptions.EveryItem, tools.ItemGroups["cs2"][0]);
        Assert.InRange(tools.OfferedItems, 1, 50);
        var texts = new ResourceManager("VirtualEconomyIndex.Web.Resources.Pages.Tools.Shared.ToolShared", typeof(ToolShared).Assembly);
        Assert.All(tools.LinkedTools.SelectMany(game => game.Value.Select(tool => (Game: game.Key, Tool: tool))), linked =>
        {
            Assert.StartsWith($"/{linked.Game}/", linked.Tool.Path, StringComparison.Ordinal);
            Assert.NotNull(texts.GetString($"Linked:{linked.Tool.Key}:Title", System.Globalization.CultureInfo.InvariantCulture));
            Assert.NotNull(texts.GetString($"Linked:{linked.Tool.Key}:Summary", System.Globalization.CultureInfo.InvariantCulture));
        });
        var rates = fee.ToRates();
        Assert.Equal(5m, rates.SteamFeePercent);
        Assert.Equal(10m, rates.PublisherFeePercent);
    }

    [Theory]
    [InlineData("Tools:SteamMarketFee:SteamFeePercent", "101")]
    [InlineData("Tools:SteamMarketFee:PublisherFeePercent", "101")]
    [InlineData("Tools:SteamMarketFee:SteamFeePercent", "-1")]
    public void A_rate_outside_zero_to_one_hundred_is_rejected(string key, string value)
    {
        var configuration = new ConfigurationBuilder().AddJsonFile(ConfigurationFilePath).AddInMemoryCollection([new(key, value)]).Build();
        using var provider = BuildProvider(configuration);

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<SteamMarketFeeOptions>>().Value);
    }

    [Fact]
    public void A_rate_of_one_hundred_is_accepted()
    {
        var configuration = new ConfigurationBuilder().AddJsonFile(ConfigurationFilePath).AddInMemoryCollection([new("Tools:SteamMarketFee:SteamFeePercent", "100")]).Build();
        using var provider = BuildProvider(configuration);

        Assert.Equal(100m, provider.GetRequiredService<IOptions<SteamMarketFeeOptions>>().Value.SteamFeePercent);
    }

    [Fact]
    public void The_module_registers_the_catalogue_with_every_descriptor()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IToolDescriptor>(new FakeToolDescriptor("cs2", "alpha"));
        new ToolsModule().Register(services, new ConfigurationBuilder().Build(), new TestEnvironment());
        using var provider = services.BuildServiceProvider();

        Assert.NotNull(provider.GetRequiredService<ToolCatalogue>().Find("cs2", "alpha"));
    }

    [Fact]
    public void The_disclaimer_resource_holds_the_exact_text_of_the_compliance_document()
    {
        var assembly = typeof(ToolShared).Assembly;
        var resources = new ResourceManager("VirtualEconomyIndex.Web.Resources.Pages.Tools.Shared.ToolShared", assembly);

        var text = resources.GetString("DisclaimerText", System.Globalization.CultureInfo.InvariantCulture);

        Assert.Equal(
            "Informational only, not financial, investment or tax advice. Virtual items are not regulated financial instruments; they can lose all value and the publisher of the game can change or remove them at any time. Past prices do not indicate future prices.",
            text);
    }

    private static ServiceProvider BuildProvider(IConfiguration configuration)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddTools(configuration);
        return services.BuildServiceProvider();
    }

    private sealed class TestEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Test";

        public string ApplicationName { get; set; } = "Test";

        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;

        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = new Microsoft.Extensions.FileProviders.NullFileProvider();
    }
}
