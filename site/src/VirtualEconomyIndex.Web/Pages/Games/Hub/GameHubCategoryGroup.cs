namespace VirtualEconomyIndex.Web.Pages.Games.Hub;

/// <summary>The further categories that begin with one letter, or with a digit ("0-9").</summary>
public sealed record GameHubCategoryGroup(string Letter, IReadOnlyList<GameHubCategoryCard> Categories)
{
    private const string DigitGroup = "0-9";

    public static IReadOnlyList<GameHubCategoryGroup> From(IEnumerable<GameHubCategoryCard> categories) =>
        [.. categories
            .OrderBy(category => category.Name, StringComparer.OrdinalIgnoreCase)
            .GroupBy(category => char.IsLetter(category.Name[0]) ? category.Name[..1].ToUpperInvariant() : DigitGroup, StringComparer.Ordinal)
            .Select(group => new GameHubCategoryGroup(group.Key, [.. group]))];
}
