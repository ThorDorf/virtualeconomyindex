using VirtualEconomyIndex.Web.Features.Analytics;

namespace VirtualEconomyIndex.Web.Tests.Features.Analytics;

public sealed class PageListReadingTests
{
    private const string Calculator = "/eve/tools/what-if-you-had-bought/";
    private const string NoSource = "No source";

    private static readonly DateOnly Day = new(2026, 12, 29);

    private static readonly VisitorOptions Options = new()
    {
        NoAddressSource = NoSource,
        PageListReading = new PageListReadingOptions { ChoicesCountedFrom = Day, MinimumPages = 30, MaximumVisitsPerPage = 4 },
    };

    [Fact]
    public void ProgramThatOpensManyPagesOnceIsFoundAndPeopleOfThatDayStay()
    {
        List<VisitorLanding> people = [new(NoSource, "/", 11), new(NoSource, "/stories/", 40), new("Google", "/cs2/items/one/", 8)];

        var found = PageListReading.Find(Day, [.. people, .. Scattered(900)], Options);

        Assert.Equal(900, found.Count);
        Assert.Empty(found.Intersect(people));
    }

    [Fact]
    public void ManyPeopleOnOnePageWithoutASourceStay() =>
        Assert.Empty(PageListReading.Find(Day, [new(NoSource, "/stories/", 900), new(NoSource, "/", 60), .. Scattered(29)], Options));

    [Fact]
    public void DayWithAsManyScatteredVisitsFromKnownSourcesKeepsThoseWithoutASource() =>
        Assert.Empty(PageListReading.Find(Day, [.. Scattered(100).Select(landing => landing with { Source = "Google" }), .. Scattered(100)], Options));

    [Fact]
    public void ManyPeopleFromOneLinkDoNotHideAProgram() =>
        Assert.Equal(100, PageListReading.Find(Day, [new("Reddit", "/warframe/items/rhino-prime-set/", 2000), .. Scattered(100)], Options).Count);

    [Fact]
    public void ManyAddressesOfOneCalculatorAreAProgramAndOneSharedAddressIsNot()
    {
        VisitorLanding shared = new(NoSource, Calculator, 40, "ffff");

        var found = PageListReading.Find(Day, [shared, .. Enumerable.Range(1, 400).Select(number => new VisitorLanding(NoSource, Calculator, 1, $"{number:x4}"))], Options);

        Assert.Equal(400, found.Count);
        Assert.DoesNotContain(shared, found);
    }

    [Fact]
    public void BeforeAddressesWereCountedApartTheCalculatorsGoWithTheProgram()
    {
        VisitorLanding calculator = new(NoSource, Calculator, 403);

        Assert.Contains(calculator, PageListReading.Find(Day.AddDays(-1), [calculator, .. Scattered(700)], Options));
        Assert.DoesNotContain(calculator, PageListReading.Find(Day, [calculator, .. Scattered(700)], Options));
        Assert.Empty(PageListReading.Find(Day.AddDays(-1), [calculator], Options));
    }

    private static IEnumerable<VisitorLanding> Scattered(int pages) =>
        Enumerable.Range(1, pages).Select(number => new VisitorLanding(NoSource, $"/osrs/items/{number}/", 1));
}
