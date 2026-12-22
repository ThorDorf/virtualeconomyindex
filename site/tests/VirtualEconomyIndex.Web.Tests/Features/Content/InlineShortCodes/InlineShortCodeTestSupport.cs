using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Data.Fees;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Data.Queries.Marketplaces;
using VirtualEconomyIndex.Domain.Calculators.MarketplaceProfit;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Hosting;
using VirtualEconomyIndex.Web.Tests.Components.Formatting;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes;

/// <summary>Builders for the services, read models and invocations the resolver tests share.</summary>
internal static class InlineShortCodeTestSupport
{
    public static readonly DateTimeOffset Now = new(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);

    public static readonly ShortCodeContext GameContext = new("/cs2/guides/example/", "cs2");

    public static FakeTimeProvider Clock { get; } = CreateClock();

    public static DisplayFormatter Formatter { get; } = DisplayFormatterFactory.Create(
        new VirtualEconomyIndex.Web.Components.Formatting.FreshnessOptions { AgeingAfterMinutes = 15, StaleAfterMinutes = 360 });

    public static InlineValueHtml Values { get; } = CreateValues();

    public static CurrentPriceFilter PriceFilter { get; } = new(Formatter, Clock);

    public static IOptions<InlineShortCodeOptions> Options(Action<InlineShortCodeOptions>? configure = null)
    {
        var options = new InlineShortCodeOptions();
        configure?.Invoke(options);
        return Microsoft.Extensions.Options.Options.Create(options);
    }

    public static ShortCodeInvocation Invocation(string name, params string[] arguments) => new(name, arguments, IsBlock: false);

    public static string Render(ShortCodeResult? result)
    {
        var inline = Assert.IsType<InlineShortCodeResult>(result);
        return Render(inline.Html);
    }

    public static string Render(IHtmlContent html)
    {
        using var writer = new StringWriter();
        html.WriteTo(writer, System.Text.Encodings.Web.HtmlEncoder.Default);
        return writer.ToString();
    }

    public static PriceReadModel Price(decimal amount, string? marketplaceName = null, int ageMinutes = 5) =>
        new(amount, "USD", marketplaceName, marketplaceName?.ToLowerInvariant(), Now.UtcDateTime.AddMinutes(-ageMinutes));

    public static ItemPageReadModel ItemPage(params ItemPageVariantReadModel[] variants) =>
        new(
            new ItemPageGameReadModel(1, "cs2", "Counter-Strike 2", "CS2"),
            new ItemPageItemReadModel(10, "AK-47 | Redline", "ak-47-redline", null, null, null, null, ItemStatus.Active, "weapon", ItemClassTemplate.Item, null, null, null),
            IndexState.Indexable,
            [],
            variants.Length == 0 ? null : variants[0].Identifier,
            variants,
            [],
            [],
            [],
            []);

    public static ItemPageVariantReadModel Variant(
        int identifier,
        string slug,
        PriceReadModel? referencePrice,
        PriceReadModel? lowestPrice = null,
        decimal? change24Hours = null,
        decimal? change7Days = null,
        decimal? change30Days = null) =>
        new(identifier, slug, slug, null, referencePrice, lowestPrice, 3, null, change24Hours, change7Days, change30Days, null, 0, 0m);

    public static VariantPageReadModel VariantPage(PriceReadModel? referencePrice) =>
        new(
            new VariantPageGameReadModel(1, "cs2", "Counter-Strike 2", "CS2"),
            new VariantPageItemReadModel(10, "AK-47 | Redline", "ak-47-redline", null, null),
            new VariantPageVariantReadModel(11, "field-tested", "Field-Tested", null, null),
            IndexState.Indexable,
            referencePrice,
            null,
            null,
            null,
            null,
            null,
            [],
            []);

    public static ContainerPageReadModel ContainerPage(
        PriceReadModel? referencePrice,
        ContainerPageKeyReadModel? key = null,
        ContainerPageValuationReadModel? valuation = null) =>
        new(
            new ContainerPageGameReadModel(1, "cs2", "Counter-Strike 2", "CS2"),
            new ContainerPageContainerReadModel(5, ContainerType.Case, null, 50, "Kilowatt Case", "kilowatt-case", null, null, null, ItemStatus.Active),
            IndexState.Indexable,
            referencePrice,
            key,
            [],
            valuation,
            [],
            []);

    public static IndexPageReadModel IndexPage(
        decimal? lastClose = 1042.37m,
        decimal? change7Days = 1.5m,
        decimal? change30Days = -2.25m,
        decimal? change1Year = 40m) =>
        new(
            new IndexPageIndexReadModel(1, "cs2-100", "VEI CS2 100", "cs2", 1000m, new DateOnly(2025, 1, 1), lastClose, Now.UtcDateTime, null),
            IndexState.Indexable,
            [],
            new IndexPageStatisticsReadModel(change7Days, change30Days, change1Year, null, null, null, null, 100, null, 10),
            lastClose is null ? null : new IndexPageCloseReadModel(lastClose.Value, new DateOnly(2026, 12, 18)),
            null,
            []);

    public static MarketplacePageReadModel MarketplacePage(string slug, string name, DateOnly? verifiedOn = null) =>
        new(
            new MarketplacePageMarketplaceReadModel(1, name, name, slug, "https://example.test", MarketplaceType.PeerToPeer, PermissionStatus.Granted),
            IndexState.Indexable,
            new MarketplaceFeeSettings(name, new MarketplaceFeeSchedule(MarketplaceFeeModel.Percentage, 2.5m, 15m, 1m, 3m), MarketplaceFeeNotes.None, verifiedOn, null, verifiedOn is not null),
            [],
            0.1m,
            [],
            [],
            null,
            []);

    private static FakeTimeProvider CreateClock()
    {
        var clock = new FakeTimeProvider();
        clock.SetUtcNow(Now);
        return clock;
    }

    private static InlineValueHtml CreateValues()
    {
        var provider = new ServiceCollection()
            .AddLogging()
            .AddLocalization(options => options.ResourcesPath = WebHostServiceCollectionExtensions.ResourcesPath)
            .BuildServiceProvider();
        return new InlineValueHtml(Formatter, provider.GetRequiredService<IStringLocalizer<InlineShortCodesModule>>());
    }
}
