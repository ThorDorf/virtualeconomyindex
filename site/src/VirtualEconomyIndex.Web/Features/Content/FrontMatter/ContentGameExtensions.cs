using System.Text.Json;

namespace VirtualEconomyIndex.Web.Features.Content.FrontMatter;

/// <summary>The slug of the game of a content file.</summary>
public static class ContentGameExtensions
{
    /// <summary>The slug, such as <c>dota2</c> or <c>yu-gi-oh</c>; null for a file about all games.</summary>
    public static string? ToGameSlug(this ContentGame game) =>
        game == ContentGame.All ? null : JsonNamingPolicy.KebabCaseLower.ConvertName(game.ToString());
}
