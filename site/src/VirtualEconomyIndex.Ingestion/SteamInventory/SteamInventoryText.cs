using System.Text.Json;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Ingestion.SteamInventory;

/// <summary>Reads the text that Steam shows at an inventory address when a player opens it in their own browser and brings it along.</summary>
public sealed class SteamInventoryText(IOptions<SteamInventoryOptions> options)
{
    /// <summary>Where a player sees their own inventory of a game as text.</summary>
    public string Address(string steamIdentifier, string gameSlug)
    {
        var game = options.Value.Games[gameSlug];
        return FormattableString.Invariant($"https://steamcommunity.com/inventory/{steamIdentifier}/{game.ApplicationIdentifier}/{game.ContextIdentifier}?l=english&count={options.Value.PageSize}");
    }

    /// <summary>The game and its items, or null when the text is not a whole inventory of one of the games.</summary>
    public SteamInventoryTextResult? Read(string? text)
    {
        SteamInventoryPage? page;
        try
        {
            page = string.IsNullOrWhiteSpace(text) ? null : JsonSerializer.Deserialize<SteamInventoryPage>(text);
        }
        catch (JsonException)
        {
            return null;
        }

        if (page is not { Success: 1, Assets: [{ } first, ..] })
        {
            return null;
        }

        var gameSlug = options.Value.Games.FirstOrDefault(game => game.Value.ApplicationIdentifier == first.ApplicationIdentifier).Key;
        if (gameSlug is null)
        {
            return null;
        }

        var quantities = new Dictionary<string, int>(StringComparer.Ordinal);
        SteamInventoryPageLines.Add(page, quantities);
        return new SteamInventoryTextResult(gameSlug, [.. quantities.Select(pair => new SteamInventoryLine(pair.Key, pair.Value))], page.MoreItems == 0);
    }
}

/// <summary>What the text of an inventory holds.</summary>
/// <param name="GameSlug">The game.</param>
/// <param name="Lines">Its items.</param>
/// <param name="IsWhole">False when Steam put only the first pieces of a very large inventory into the text.</param>
public sealed record SteamInventoryTextResult(string GameSlug, IReadOnlyList<SteamInventoryLine> Lines, bool IsWhole);
