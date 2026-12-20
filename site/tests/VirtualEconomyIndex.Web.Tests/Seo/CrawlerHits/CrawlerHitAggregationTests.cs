using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Web.Seo.CrawlerHits;

namespace VirtualEconomyIndex.Web.Tests.Seo.CrawlerHits;

public sealed class CrawlerHitAggregationTests
{
    [Fact]
    public void One_value_is_its_own_median_and_95th_percentile()
    {
        Assert.Equal(7, CrawlerHitAggregation.Median([7]));
        Assert.Equal(7, CrawlerHitAggregation.NearestRankPercentile95([7]));
    }

    [Fact]
    public void Two_values_give_the_rounded_mean_as_median_and_the_larger_as_95th_percentile()
    {
        Assert.Equal(2, CrawlerHitAggregation.Median([2, 1]));
        Assert.Equal(15, CrawlerHitAggregation.Median([10, 20]));
        Assert.Equal(2, CrawlerHitAggregation.NearestRankPercentile95([2, 1]));
    }

    [Fact]
    public void Twenty_values_give_the_mean_of_the_middle_two_and_the_19th_value()
    {
        var values = Enumerable.Range(1, 20).Reverse().ToArray();

        Assert.Equal(11, CrawlerHitAggregation.Median(values));
        Assert.Equal(19, CrawlerHitAggregation.NearestRankPercentile95(values));
    }

    [Fact]
    public void Entries_are_aggregated_per_date_crawler_page_type_and_status()
    {
        var time = new DateTime(2026, 12, 19, 10, 0, 0, DateTimeKind.Utc);
        var entries = new[]
        {
            new CrawlerHitEntry(time, "Googlebot", null, "/a/", 200, 10, 100),
            new CrawlerHitEntry(time, "Googlebot", null, "/b/", 200, 30, 50),
            new CrawlerHitEntry(time, "Googlebot", null, "/c/", 404, 5, 0),
            new CrawlerHitEntry(time.AddDays(1), "Googlebot", null, "/a/", 200, 7, 1),
        };

        var aggregates = CrawlerHitAggregation.Aggregate(entries, path => path == "/c/" ? "Other" : "Item");

        Assert.Equal(3, aggregates.Count);
        var first = aggregates[0];
        Assert.Equal(new CrawlerHitAggregate(new DateOnly(2026, 12, 19), "Googlebot", "Item", 200, 2, 20, 30, 150), first);
        Assert.Equal(new CrawlerHitAggregate(new DateOnly(2026, 12, 19), "Googlebot", "Other", 404, 1, 5, 5, 0), aggregates[1]);
        Assert.Equal(new DateOnly(2026, 12, 20), aggregates[2].HitDate);
    }

    [Fact]
    public void Merging_adds_counts_and_bytes_weights_the_median_and_keeps_the_larger_95th_percentile()
    {
        var date = new DateOnly(2026, 12, 19);
        var merged = CrawlerHitAggregation.Merge(
        [
            new CrawlerHitAggregate(date, "Googlebot", "Item", 200, 3, 10, 40, 300),
            new CrawlerHitAggregate(date, "Googlebot", "Item", 200, 1, 50, 30, 100),
            new CrawlerHitAggregate(date, "Bingbot", "Item", 200, 1, 5, 5, 1),
        ]);

        Assert.Equal(2, merged.Count);
        Assert.Equal(new CrawlerHitAggregate(date, "Bingbot", "Item", 200, 1, 5, 5, 1), merged[0]);
        Assert.Equal(new CrawlerHitAggregate(date, "Googlebot", "Item", 200, 4, 20, 40, 400), merged[1]);
    }
}
