using System.Text.Json;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Web.Pages.Games.Loadout;

/// <summary>Every offer of today and the loadout of every colour and budget; an offer is named by its position.</summary>
/// <param name="Offers">Every skin that has a price, in each of its exteriors.</param>
/// <param name="Picks">By colour, then by budget in the order of the settings: one position per slot, null for a slot that is left out.</param>
public sealed record LoadoutSets(IReadOnlyList<LoadoutOffer> Offers, IReadOnlyDictionary<string, IReadOnlyList<IReadOnlyList<int?>>> Picks);

/// <summary>Works out the loadouts from the current prices and keeps them until prices change.</summary>
public sealed class LoadoutReader(
    ILoadoutQuery query,
    IGameListQuery gameListQuery,
    ICachedQuery cachedQuery,
    IOptions<LoadoutOptions> options,
    TimeProvider timeProvider)
{
    private const string ResourceName = "VirtualEconomyIndex.Web.Pages.Games.Loadout.loadout-skins.json";
    private const string NameSeparator = " | ";
    private const string StarPrefix = "\u2605 ";
    private static readonly Dictionary<string, string> NothingKept = [];
    private static readonly Lazy<Dictionary<string, LoadoutSkin>> Skins = new(ReadSkins);

    /// <summary>Null while the game is not released or a colour has no loadout, for example because prices are old.</summary>
    public async Task<LoadoutSets?> GetAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if ((await gameListQuery.GetAsync(cancellationToken)).Games.FirstOrDefault(game => game.Slug == settings.GameSlug) is not { } game)
        {
            return null;
        }

        return await cachedQuery.GetOrCreateAsync(
            $"Loadout:{game.Slug}",
            QueryCachePolicyNames.Tool,
            [CacheTags.Prices(game.GameIdentifier), CacheTags.Catalogue(game.GameIdentifier)],
            async token => Build(
                await query.GetAsync(
                    game.GameIdentifier,
                    Skins.Value.Keys,
                    settings.VariantSlugs,
                    settings.MinimumMarketplaceCount,
                    timeProvider.GetUtcNow().UtcDateTime.AddHours(-settings.MaximumPriceAgeHours),
                    token),
                settings),
            cancellationToken);
    }

    /// <summary>The next skin of the colour for one slot, best match first; it stays, and the rest makes room for it in the budget.</summary>
    public static IReadOnlyList<LoadoutOffer?>? Swap(
        LoadoutSets sets,
        string colour,
        int budget,
        IReadOnlyDictionary<string, string> keptSlugs,
        string slot,
        string currentSlug,
        LoadoutOptions options)
    {
        ArgumentNullException.ThrowIfNull(sets);
        List<string> slugs = [.. sets.Offers
            .Where(offer => offer.Skin.Slot == slot && offer.Skin.Matches.ContainsKey(colour))
            .Select(offer => offer.Skin)
            .Distinct()
            .OrderByDescending(skin => skin.Matches[colour])
            .ThenBy(skin => skin.Slug, StringComparer.Ordinal)
            .Select(skin => skin.Slug)];
        var from = slugs.IndexOf(currentSlug);
        for (var distance = 1; distance < slugs.Count; distance++)
        {
            var kept = new Dictionary<string, string>(keptSlugs, StringComparer.Ordinal) { [slot] = slugs[(from + distance) % slugs.Count] };
            if (LoadoutChooser.Choose(sets.Offers, colour, budget, kept, options) is { } loadout)
            {
                return loadout;
            }
        }

        return null;
    }

    private static LoadoutSets? Build(IReadOnlyList<LoadoutPriceReadModel> prices, LoadoutOptions settings)
    {
        List<LoadoutOffer> offers = [.. prices.Select(price =>
        {
            var parts = price.ItemName.Replace(StarPrefix, string.Empty, StringComparison.Ordinal).Split(NameSeparator, 2);
            return new LoadoutOffer(
                Skins.Value[price.ItemSlug],
                parts[0],
                parts[^1],
                price.VariantLabel,
                (int)Math.Round(price.Price * 100m, MidpointRounding.AwayFromZero),
                price.PagePath,
                price.ImageSourceUrl);
        }).Where(offer => offer.Cents > 0)];
        var positions = offers.Select((offer, position) => (offer, position)).ToDictionary(pair => pair.offer, pair => pair.position);
        var picks = new Dictionary<string, IReadOnlyList<IReadOnlyList<int?>>>(StringComparer.Ordinal);
        foreach (var colour in settings.Colours)
        {
            var ladder = new List<IReadOnlyList<int?>>();
            foreach (var budget in settings.Budgets)
            {
                if (LoadoutChooser.Choose(offers, colour, budget, NothingKept, settings) is not { } loadout)
                {
                    return null;
                }

                ladder.Add([.. loadout.Select(offer => offer is null ? (int?)null : positions[offer])]);
            }

            picks[colour] = ladder;
        }

        return new LoadoutSets(offers, picks);
    }

    private static Dictionary<string, LoadoutSkin> ReadSkins()
    {
        using var stream = typeof(LoadoutReader).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"The resource {ResourceName} is missing.");
        return JsonSerializer.Deserialize<List<LoadoutSkin>>(stream, JsonSerializerOptions.Web)!.ToDictionary(skin => skin.Slug, StringComparer.Ordinal);
    }
}
