using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.SourceHistory;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Pricing.PurchaseHistoryQuery;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class PurchaseHistoryQueryTests(DatabaseFixture fixture)
{
    [Fact]
    public async Task ReturnsOnlyDaysWithAPriceAndSaysWhichAreReconstructed()
    {
        var today = DateOnly.FromDateTime(DatabaseFixture.SampleNowUtc);
        await using var context = fixture.CreateContext();
        var variant = await context.Set<ItemVariant>().AsNoTracking().OrderBy(row => row.Identifier).FirstAsync();
        var table = context.Set<ReferencePriceDaily>().Where(row => row.VariantIdentifier == variant.Identifier);
        var backcastDay = today.AddDays(-4);
        var emptyDay = today.AddDays(-3);
        var missingDay = today.AddDays(-2);
        await table.Where(row => row.PriceDate == backcastDay).ExecuteUpdateAsync(row => row.SetProperty(day => day.HistoryBasis, HistoryBasis.Backcast));
        await table.Where(row => row.PriceDate == emptyDay).ExecuteUpdateAsync(row => row.SetProperty(day => day.ClosePrice, (decimal?)null));
        await table.Where(row => row.PriceDate == missingDay).ExecuteDeleteAsync();
        try
        {
            await using var provider = fixture.CreateServiceProvider(services => services.AddPurchaseHistoryQuery(fixture.SampleConfiguration));
            var query = provider.GetRequiredService<IPurchaseHistoryQuery>();

            fixture.StatementCounter.Reset();
            var days = await query.GetAsync(variant.GameIdentifier, variant.Identifier, today.AddDays(-5), CancellationToken.None);
            await query.GetAsync(variant.GameIdentifier, variant.Identifier, today.AddDays(-5), CancellationToken.None);

            Assert.Equal(1, fixture.StatementCounter.Count);
            Assert.Equal([today.AddDays(-5), backcastDay, today.AddDays(-1), today], days.Select(day => day.Date));
            Assert.Equal([false, true, false, false], days.Select(day => day.IsReconstructed));
            Assert.All(days, day => Assert.True(day.Close > 0m));
            Assert.Empty(await query.GetAsync(variant.GameIdentifier, 999_999_999, today.AddDays(-5), CancellationToken.None));
        }
        finally
        {
            await fixture.ResetAsync();
        }
    }

    [Fact]
    public async Task ItemsWithHistoryNeedACurrentPriceAndACloseInTheAskedDays()
    {
        var today = DateOnly.FromDateTime(DatabaseFixture.SampleNowUtc);
        await using var context = fixture.CreateContext();
        var variants = await (
            from item in context.Set<Item>().AsNoTracking()
            join variant in context.Set<ItemVariant>().AsNoTracking() on item.Identifier equals variant.ItemIdentifier
            join price in context.Set<ReferencePrice>().AsNoTracking() on variant.Identifier equals price.VariantIdentifier
            where price.Price != null && context.Set<ReferencePriceDaily>().Any(row => row.VariantIdentifier == variant.Identifier && row.ClosePrice > 0m)
            select new { item.GameIdentifier, item.Slug, item.Identifier, Variant = variant.Identifier }).ToListAsync();
        var items = variants.Where(row => row.GameIdentifier == variants[0].GameIdentifier).GroupBy(row => row.Slug).Take(3).ToList();
        Assert.Equal(3, items.Count);
        var (known, withoutPrice, withoutDays) = (items[0], items[1], items[2]);
        var priceless = withoutPrice.Select(row => row.Variant).ToList();
        var dayless = withoutDays.Select(row => row.Variant).ToList();
        await context.Set<ReferencePrice>().Where(row => priceless.Contains(row.VariantIdentifier)).ExecuteUpdateAsync(row => row.SetProperty(price => price.Price, (decimal?)null));
        await context.Set<ReferencePriceDaily>().Where(row => dayless.Contains(row.VariantIdentifier) && row.PriceDate < today).ExecuteDeleteAsync();
        try
        {
            await using var provider = fixture.CreateServiceProvider(services => services.AddPurchaseHistoryQuery(fixture.SampleConfiguration));
            var query = provider.GetRequiredService<IPurchaseHistoryQuery>();

            var found = await query.GetItemsWithHistoryAsync(
                variants[0].GameIdentifier, [known.Key, withoutPrice.Key, withoutDays.Key, "unknown"], today.AddDays(-365), today.AddDays(-2), CancellationToken.None);

            Assert.Equal([known.Key], found);
            Assert.Empty(await query.GetItemsWithHistoryAsync(variants[0].GameIdentifier, [], today.AddDays(-365), today, CancellationToken.None));
        }
        finally
        {
            await fixture.ResetAsync();
        }
    }
}
