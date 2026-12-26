using VirtualEconomyIndex.Web.Features.Analytics;

namespace VirtualEconomyIndex.Web.Tests.Features.Analytics;

public sealed class PageListReadingTests
{
    private const string NoSource = "No source";

    private static readonly VisitorOptions Options = new()
    {
        NoAddressSource = NoSource,
        PageListReading = new PageListReadingOptions { MinimumPages = 30, MaximumVisitsPerPage = 4 },
    };

    [Fact]
    public void ProgramThatOpensManyPagesOnceIsFoundAndPeopleOfThatDayStay()
    {
        List<VisitorLanding> people = [new(NoSource, "/", 11), new(NoSource, "/stories/", 40), new("Google", "/cs2/items/one/", 8)];

        var found = PageListReading.Find([.. people, .. Scattered(900)], Options);

        Assert.Equal(900, found.Count);
        Assert.Empty(found.Intersect(people));
    }

    [Fact]
    public void ManyPeopleOnOnePageWithoutASourceStay() =>
        Assert.Empty(PageListReading.Find([new(NoSource, "/stories/", 900), new(NoSource, "/", 60), .. Scattered(29)], Options));

    [Fact]
    public void DayWithMoreVisitsFromKnownSourcesKeepsItsScatteredVisits() =>
        Assert.Empty(PageListReading.Find([new("Google", "/cs2/items/one/", 100), .. Scattered(100)], Options));

    private static IEnumerable<VisitorLanding> Scattered(int pages) =>
        Enumerable.Range(1, pages).Select(number => new VisitorLanding(NoSource, $"/osrs/items/{number}/", 1));
}
