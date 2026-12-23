namespace VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;

/// <summary>The addresses of the game: <c>/play/higher-or-lower/</c> for the default economy, <c>/play/higher-or-lower-{gameSlug}/</c> for every other.</summary>
public static class HigherOrLowerPaths
{
    public const string Default = "/play/higher-or-lower/";

    /// <summary>The address for the items of <paramref name="gameSlug"/>.</summary>
    public static string For(string gameSlug, string defaultGameSlug) =>
        string.Equals(gameSlug, defaultGameSlug, StringComparison.Ordinal) ? Default : $"/play/higher-or-lower-{gameSlug}/";
}
