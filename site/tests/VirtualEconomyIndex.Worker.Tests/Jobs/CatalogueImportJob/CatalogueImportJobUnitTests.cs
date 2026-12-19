using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Worker.Jobs.CatalogueImportJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.CatalogueImportJob;

public sealed class CatalogueImportJobUnitTests
{
    [Theory]
    [InlineData(100, 97, 2, true)]
    [InlineData(100, 98, 2, false)]
    [InlineData(100, 120, 2, false)]
    [InlineData(0, 0, 2, false)]
    [InlineData(1000, 979, 2, true)]
    public void TheShrinkGuardRefusesMoreThanTheMaximumPercent(int stored, int snapshot, int maximumPercent, bool expected)
    {
        Assert.Equal(expected, VirtualEconomyIndex.Worker.Jobs.CatalogueImportJob.CatalogueImportJob.IsShrinkTooLarge(stored, snapshot, maximumPercent));
    }

    [Fact]
    public void TheDefaultVariantIsTheNormalFieldTestedOne()
    {
        var selected = VariantImportStep.SelectDefaultVariant(
        [
            (1, (short)0, new CounterStrike2VariantAttributes(Exterior.FactoryNew, false, false)),
            (2, (short)7, new CounterStrike2VariantAttributes(Exterior.FieldTested, true, false)),
            (3, (short)2, new CounterStrike2VariantAttributes(Exterior.FieldTested, false, false)),
        ]);

        Assert.Equal(3, selected);
    }

    [Fact]
    public void WithoutANormalFieldTestedVariantTheLowestSortOrderIsTheDefault()
    {
        var selected = VariantImportStep.SelectDefaultVariant(
        [
            (1, (short)7, new CounterStrike2VariantAttributes(Exterior.FieldTested, true, false)),
            (2, (short)1, new CounterStrike2VariantAttributes(Exterior.MinimalWear, false, false)),
        ]);

        Assert.Equal(2, selected);
        Assert.Null(VariantImportStep.SelectDefaultVariant([]));
    }

    [Fact]
    public void TheSavedStateRoundTripsAndAddsCountsPerTable()
    {
        var state = new CatalogueImportJobState("hash", true, 300, 4, false, [])
            .Add(new CatalogueImportCounts("items", 2, 0, 1))
            .Add(new CatalogueImportCounts("items", 3, 1, 0));

        var read = CatalogueImportJobState.Deserialize(state.Serialize());

        Assert.NotNull(read);
        Assert.Equal("hash", read.ContentHash);
        Assert.Equal(300, read.NextStepOrder);
        Assert.Equal(4, read.NextBatchIndex);
        Assert.True(read.AnyRowAdded);
        Assert.Equal(new CatalogueImportCounts("items", 5, 1, 1), Assert.Single(read.Counts));
        Assert.Null(CatalogueImportJobState.Deserialize("not json"));
        Assert.Null(CatalogueImportJobState.Deserialize(null));
    }

    [Fact]
    public async Task BatchesStopAtTheDeadlineAfterAtLeastOneBatch()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2027, 1, 1, 12, 0, 0, TimeSpan.Zero));
        var context = new CatalogueImportContext(1, false, clock.GetUtcNow().UtcDateTime) { DeadlineUtc = clock.GetUtcNow().UtcDateTime, FirstBatchIndex = 1 };
        var written = new List<int>();

        var next = await CatalogueImportBatches.RunAsync([1, 2, 3, 4, 5], 2, context, clock, batch =>
        {
            written.AddRange(batch);
            return Task.CompletedTask;
        });

        Assert.Equal([3, 4], written);
        Assert.Equal(2, next);
    }

    [Fact]
    public async Task BatchesRunToTheEndBeforeTheDeadline()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2027, 1, 1, 12, 0, 0, TimeSpan.Zero));
        var context = new CatalogueImportContext(1, false, clock.GetUtcNow().UtcDateTime) { DeadlineUtc = DateTime.MaxValue };
        var written = new List<int>();

        var next = await CatalogueImportBatches.RunAsync([1, 2, 3, 4, 5], 2, context, clock, batch =>
        {
            written.AddRange(batch);
            return Task.CompletedTask;
        });

        Assert.Equal([1, 2, 3, 4, 5], written);
        Assert.Null(next);
    }

    [Fact]
    public void TheSnapshotCacheReturnsOnlyTheSameContentHash()
    {
        var cache = new CatalogueSnapshotCache();
        var snapshot = TestCatalogue.Standard(contentHash: "one");
        cache.Set(snapshot);

        Assert.Same(snapshot, cache.Get("one"));
        Assert.Null(cache.Get("two"));
        cache.Clear();
        Assert.Null(cache.Get("one"));
    }
}
