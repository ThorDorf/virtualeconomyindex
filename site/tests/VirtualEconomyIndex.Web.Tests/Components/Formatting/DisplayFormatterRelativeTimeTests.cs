using VirtualEconomyIndex.Web.Components.Formatting;

namespace VirtualEconomyIndex.Web.Tests.Components.Formatting;

public sealed class DisplayFormatterRelativeTimeTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 14, 5, 0, TimeSpan.Zero);

    private readonly DisplayFormatter formatter = DisplayFormatterFactory.Create();

    [Theory]
    [InlineData(0, "just now")]
    [InlineData(59, "just now")]
    [InlineData(60, "1 minute ago")]
    [InlineData(119, "1 minute ago")]
    [InlineData(240, "4 minutes ago")]
    [InlineData(59 * 60 + 59, "59 minutes ago")]
    [InlineData(60 * 60, "1 hour ago")]
    [InlineData(3 * 60 * 60, "3 hours ago")]
    [InlineData(23 * 3600 + 59 * 60, "23 hours ago")]
    [InlineData(24 * 3600, "1 day ago")]
    [InlineData(2 * 86400, "2 days ago")]
    [InlineData(6 * 86400 + 23 * 3600, "6 days ago")]
    [InlineData(7 * 86400, "9 Dec 2026")]
    [InlineData(30 * 86400, "16 Nov 2026")]
    public void The_age_is_printed_with_the_thresholds_of_section_5_4(int ageInSeconds, string expected)
    {
        Assert.Equal(expected, formatter.FormatRelativeTime(Now.AddSeconds(-ageInSeconds), Now));
    }

    [Fact]
    public void A_future_value_prints_the_date()
    {
        Assert.Equal("17 Dec 2026", formatter.FormatRelativeTime(Now.AddDays(1), Now));
        Assert.Equal("16 Dec 2026", formatter.FormatRelativeTime(Now.AddSeconds(1), Now));
    }

    [Fact]
    public void Values_with_an_offset_are_compared_as_instants()
    {
        var sameInstant = new DateTimeOffset(2026, 12, 16, 16, 1, 0, TimeSpan.FromHours(2));

        Assert.Equal("4 minutes ago", formatter.FormatRelativeTime(sameInstant, Now));
    }

    [Fact]
    public void The_resource_file_contains_no_abbreviated_words()
    {
        var path = Path.Combine(
            RepositoryRoot(),
            "site",
            "src",
            "VirtualEconomyIndex.Web",
            "Resources",
            "Components",
            "Formatting",
            "DisplayFormatter.resx");
        var text = File.ReadAllText(path);

        foreach (var abbreviation in new[] { " min ", " min<", " mins", " hr ", " hrs", " sec ", " secs", "1h", "1d", "1m " })
        {
            Assert.DoesNotContain(abbreviation, text, StringComparison.Ordinal);
        }
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "site", "VirtualEconomyIndex.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("The repository root was not found.");
    }
}
