using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace VirtualEconomyIndex.Web.Tests.Pages.Games.Hub;

/// <summary>A section whose order lies in no range of the page disappears without an error, as the currency ladder did after a merge.</summary>
public sealed partial class GameHubSectionRangeTests
{
    [Fact]
    public void The_ranges_of_the_page_leave_no_order_out()
    {
        var page = File.ReadAllText(PagePath());

        var ranges = SectionRange().Matches(page).Select(match => (From: Number(match.Groups[1]), To: Number(match.Groups[2]))).ToList();

        Assert.Equal(0, ranges[0].From);
        Assert.All(ranges.Zip(ranges.Skip(1)), pair => Assert.Equal(pair.First.To, pair.Second.From));
        Assert.Equal(1000, ranges[^1].To);
    }

    private static int Number(Group group) => int.Parse(group.Value, CultureInfo.InvariantCulture);

    private static string PagePath([CallerFilePath] string sourceFilePath = "") => Path.GetFullPath(Path.Combine(
        Path.GetDirectoryName(sourceFilePath)!, "../../../../../src/VirtualEconomyIndex.Web/Pages/Games/Hub/GameHub.cshtml"));

    [GeneratedRegex(@"PageSectionRange\(Model\.Sections, (\d+), (\d+)\)")]
    private static partial Regex SectionRange();
}
