namespace VirtualEconomyIndex.Web.Seo.Patterns;

/// <summary>
/// The league whose prices a game shows, for titles and headings: players search for a price together with the name of the
/// league. It is the one setting <c>Connectors:&lt;name&gt;:League</c> of the price source, so a new league is changed in one place.
/// </summary>
public sealed class LeagueNames(IConfiguration configuration)
{
    private const string NoName = "current";

    private readonly Dictionary<string, string> nameOfGame = configuration.GetSection("Connectors").GetChildren()
        .Where(connector => !string.IsNullOrWhiteSpace(connector["League"]) && !string.IsNullOrWhiteSpace(connector["GameSlug"]))
        .GroupBy(connector => connector["GameSlug"]!, StringComparer.Ordinal)
        .ToDictionary(connectors => connectors.Key, connectors => connectors.First()["League"]!, StringComparer.Ordinal);

    /// <summary>The name of the league, or "current" for a game without one, so that "the current league" can always be written.</summary>
    public string Of(string gameSlug) => nameOfGame.GetValueOrDefault(gameSlug, NoName);
}
