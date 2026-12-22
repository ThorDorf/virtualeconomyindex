using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace VirtualEconomyIndex.Worker.Jobs.OldSchoolRuneScapeHistoryImportJob;

/// <summary>
/// The items named on the price list pages of the game: every <c>Name</c> under the section, so also the materials of a
/// training method. They get their history first and their trades kept, also when they are not among the most traded.
/// </summary>
internal static class ListedItemNames
{
    private const string NameKey = ":Name";

    /// <summary>The names as a JSON array, for <c>MEMBER OF</c>; an empty one without such pages.</summary>
    public static string ReadAsJson(IConfiguration configuration, string section) =>
        JsonSerializer.Serialize(configuration.GetSection(section).AsEnumerable()
            .Where(setting => setting.Key.EndsWith(NameKey, StringComparison.OrdinalIgnoreCase))
            .Select(setting => setting.Value)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.Ordinal));
}
