namespace VirtualEconomyIndex.Web.Features.Content.FrontMatter;

public static class ContentGameExtensions
{
    /// <summary>True when the content belongs to the game with this slug; the names of <see cref="ContentGame"/> are the slugs without hyphens.</summary>
    public static bool HasSlug(this ContentGame? game, string? gameSlug) =>
        game is { } value
        && value != ContentGame.All
        && string.Equals(value.ToString(), gameSlug?.Replace("-", string.Empty, StringComparison.Ordinal), StringComparison.OrdinalIgnoreCase);
}
