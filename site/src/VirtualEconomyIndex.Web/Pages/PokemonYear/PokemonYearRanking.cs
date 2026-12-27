using System.Text.Json;

namespace VirtualEconomyIndex.Web.Pages.PokemonYear;

/// <summary>Every Pokémon with at least five cards, the one whose cards rose most first. The year is over, so the file never changes.</summary>
public sealed class PokemonYearRanking
{
    private const string ResourceName = "VirtualEconomyIndex.Web.Pages.PokemonYear.pokemon-year-2026.json";

    private static readonly JsonSerializerOptions Format = new(JsonSerializerDefaults.Web);

    private readonly Dictionary<string, int> ranks;

    public PokemonYearRanking()
    {
        using var stream = typeof(PokemonYearRanking).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"The resource {ResourceName} is missing.");
        Entries = JsonSerializer.Deserialize<List<PokemonYearEntry>>(stream, Format) ?? [];
        ranks = Entries.Select((entry, index) => (entry.Slug, Rank: index + 1)).ToDictionary(pair => pair.Slug, pair => pair.Rank, StringComparer.Ordinal);
    }

    public IReadOnlyList<PokemonYearEntry> Entries { get; }

    /// <summary>The place in the ranking, from 1.</summary>
    public int RankOf(PokemonYearEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return ranks[entry.Slug];
    }

    /// <summary>The Pokémon a visitor typed, as its name or as in an address; else the first whose name begins with it; else null.</summary>
    public PokemonYearEntry? Find(string? typed)
    {
        var wanted = SlugOf(typed);
        if (wanted.Length == 0)
        {
            return null;
        }

        return ranks.TryGetValue(wanted, out var rank)
            ? Entries[rank - 1]
            : Entries.Where(entry => entry.Slug.StartsWith(wanted, StringComparison.Ordinal)).MinBy(entry => entry.Slug.Length);
    }

    private static string SlugOf(string? typed)
    {
        var plain = (typed ?? string.Empty).Trim().ToLowerInvariant()
            .Replace("é", "e", StringComparison.Ordinal)
            .Replace("♀", " f", StringComparison.Ordinal)
            .Replace("♂", " m", StringComparison.Ordinal)
            .Replace("'", string.Empty, StringComparison.Ordinal)
            .Replace("’", string.Empty, StringComparison.Ordinal)
            .Replace(".", string.Empty, StringComparison.Ordinal);
        return string.Join('-', plain.Split([' ', '-', ':'], StringSplitOptions.RemoveEmptyEntries));
    }
}
