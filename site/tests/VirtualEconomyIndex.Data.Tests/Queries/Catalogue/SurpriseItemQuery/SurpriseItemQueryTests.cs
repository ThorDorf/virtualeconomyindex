using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Catalogue;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class SurpriseItemQueryTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private const string RedlineSlug = "ak-47-redline";

    /// <summary>The sample items have no pictures, so every item gets one.</summary>
    public async Task InitializeAsync()
    {
        await using var context = fixture.CreateContext();
        await context.Set<Item>().ExecuteUpdateAsync(setters => setters.SetProperty(item => item.ImageSourceUrl, "picture"));
    }

    public async Task DisposeAsync() => await fixture.ResetAsync();

    [Fact]
    public async Task HoldsPricedItemsWithAPage()
    {
        var slugs = await GetAsync("cs2");

        Assert.Contains(RedlineSlug, slugs);
        Assert.DoesNotContain("charm-lil-ava", slugs);
        Assert.Equal(slugs.Count, slugs.Distinct().Count());
    }

    [Fact]
    public async Task AnItemWhosePageIsHiddenIsLeftOut()
    {
        await using (var context = fixture.CreateContext())
        {
            await context.Set<PageIndexState>().Where(state => state.UrlPath == "/cs2/items/ak-47-redline/")
                .ExecuteUpdateAsync(setters => setters.SetProperty(state => state.State, IndexState.Hidden));
        }

        Assert.DoesNotContain(RedlineSlug, await GetAsync("cs2"));
    }

    [Fact]
    public async Task AnItemWithoutAPictureIsLeftOut()
    {
        await using (var context = fixture.CreateContext())
        {
            await context.Set<Item>().Where(item => item.Slug == RedlineSlug)
                .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.ImageSourceUrl, (string?)null));
        }

        Assert.DoesNotContain(RedlineSlug, await GetAsync("cs2"));
    }

    [Fact]
    public async Task AGameWithoutAnyPictureStillHasItems()
    {
        await using (var context = fixture.CreateContext())
        {
            await context.Set<Item>().ExecuteUpdateAsync(setters => setters.SetProperty(item => item.ImageSourceUrl, (string?)null));
        }

        Assert.Contains(RedlineSlug, await GetAsync("cs2"));
    }

    [Fact]
    public async Task AnItemWhoseListingsExpiredIsLeftOut()
    {
        await using (var context = fixture.CreateContext())
        {
            await context.Set<MarketplaceListingSummary>()
                .ExecuteUpdateAsync(setters => setters.SetProperty(summary => summary.LastSeenAtUtc, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)));
        }

        Assert.Empty(await GetAsync("cs2"));
    }

    [Fact]
    public async Task OnlyTheConfiguredKindsOfItemAreHeld()
    {
        Assert.DoesNotContain(RedlineSlug, await GetAsync("cs2", ("SurpriseItems:ClassKeys:cs2:0", "Gloves"), ("SurpriseItems:ClassKeys:cs2:1", "Gloves"), ("SurpriseItems:ClassKeys:cs2:2", "Gloves")));
    }

    [Fact]
    public async Task AnItemWithAFlatLineIsLeftOutOnceOthersHaveALine()
    {
        await using (var context = fixture.CreateContext())
        {
            var redline = await context.Set<Item>().Where(item => item.Slug == RedlineSlug).Select(item => item.DefaultVariantIdentifier).SingleAsync();
            await context.Set<ReferencePriceDaily>().Where(daily => daily.VariantIdentifier == redline)
                .ExecuteUpdateAsync(setters => setters.SetProperty(daily => daily.ClosePrice, 10m));
        }

        var slugs = await GetAsync("cs2", ("SurpriseItems:MinimumItemsWithLine", "0"), ("SurpriseItems:MinimumHistoryDays", "1"));

        Assert.DoesNotContain(RedlineSlug, slugs);
    }

    [Fact]
    public async Task AnUnknownGameHasNone() => Assert.Empty(await GetAsync("no-such-game"));

    private async Task<IReadOnlyList<string>> GetAsync(string gameSlug, params (string Key, string Value)[] settings)
    {
        var configuration = new ConfigurationBuilder()
            .AddConfiguration(fixture.SampleConfiguration)
            .AddInMemoryCollection(settings.ToDictionary(setting => setting.Key, setting => (string?)setting.Value))
            .Build();
        await using var provider = fixture.CreateServiceProvider(services => services.AddSurpriseItemQuery(configuration));
        return await provider.GetRequiredService<ISurpriseItemQuery>().GetItemSlugsAsync(gameSlug, CancellationToken.None);
    }
}
