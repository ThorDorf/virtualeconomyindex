using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Web.Tests.Seo.Routing;

/// <summary>A game list query that returns the configured slugs, or throws when <see cref="Fails"/> is set.</summary>
internal sealed class FakeGameListQuery : IGameListQuery
{
    public List<string> Slugs { get; } = [];

    public bool Fails { get; set; }

    public int CallCount { get; private set; }

    /// <summary>Runs before every answer, so that a test can hold a load open.</summary>
    public Action? BeforeAnswer { get; set; }

    public Task<GameListReadModel> GetAsync(CancellationToken cancellationToken)
    {
        CallCount++;
        BeforeAnswer?.Invoke();
        if (Fails)
        {
            throw new InvalidOperationException("The database did not answer.");
        }

        var games = Slugs
            .Select((slug, index) => new GameListEntryReadModel((short)(index + 1), slug, slug, slug, 0))
            .ToList();
        return Task.FromResult(new GameListReadModel(games));
    }
}
