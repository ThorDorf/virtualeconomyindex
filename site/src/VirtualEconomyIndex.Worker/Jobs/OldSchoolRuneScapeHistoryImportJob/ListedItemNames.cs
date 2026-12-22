using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace VirtualEconomyIndex.Worker.Jobs.OldSchoolRuneScapeHistoryImportJob;

/// <summary>
/// The items named on the price list pages of the game (<c>&lt;section&gt;:&lt;list&gt;:Items:&lt;n&gt;:Name</c>). They get their history first and
/// their trades kept, also when they are not among the most traded.
/// </summary>
internal static class ListedItemNames
{
    /// <summary>The names as a JSON array, for <c>MEMBER OF</c>; an empty one without such pages.</summary>
    public static string ReadAsJson(IConfiguration configuration, string section) =>
        JsonSerializer.Serialize(configuration.GetSection(section).GetChildren()
            .SelectMany(list => list.GetSection("Items").GetChildren())
            .Select(item => item["Name"])
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.Ordinal));
}
