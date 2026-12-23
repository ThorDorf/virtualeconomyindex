using System.Text.Json;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Web.Components.TradingCard;

/// <summary>Makes the drawn card of an item from its attributes and the looks in <see cref="TradingCardOptions"/>.</summary>
public sealed class TradingCardFactory(IOptions<TradingCardOptions> options)
{
    /// <summary>Whether the items of the game are drawn as cards.</summary>
    public bool DrawsCardsOf(string gameSlug) => options.Value.Games.ContainsKey(gameSlug);

    /// <summary>The card, or null when the game draws none or the item is no card, such as a booster box.</summary>
    /// <param name="gameSlug">The game.</param>
    /// <param name="attributesJson">The <c>items.attributes</c> of the item.</param>
    /// <param name="dailyCloses">The closes to draw, oldest first.</param>
    /// <param name="url">The page the card leads to, or null for a card that is no link.</param>
    public TradingCardContent? Create(string gameSlug, string? attributesJson, IReadOnlyList<decimal> dailyCloses, string? url = null)
    {
        if (!options.Value.Games.TryGetValue(gameSlug, out var game) || Read(attributesJson) is not { CardName: { } fullName } facts)
        {
            return null;
        }

        var (name, edition) = SplitName(fullName);
        return new TradingCardContent(name, edition, facts.Number, facts.SetName, dailyCloses, LookOf(facts, game), url);
    }

    /// <summary>"Umbreon VMAX (Alternate Art Secret)" is the name and, below it, the edition.</summary>
    internal static (string Name, string? Edition) SplitName(string fullName)
    {
        var start = fullName.IndexOf(" (", StringComparison.Ordinal);
        return start > 0 && fullName.EndsWith(')')
            ? (fullName[..start], fullName[(start + 2)..^1].Replace(") (", ", ", StringComparison.Ordinal))
            : (fullName, null);
    }

    private static TradingCardLook LookOf(CardFacts facts, TradingCardGameOptions game)
    {
        // The whole kind, such as "Normal Monster", wins before its first known word.
        var kind = facts.CardType ?? string.Empty;
        var colour = kind.Split([' ', '/'], StringSplitOptions.RemoveEmptyEntries)
            .Prepend(kind)
            .Select(word => game.Colours.GetValueOrDefault(word))
            .FirstOrDefault(found => found is not null) ?? game.OtherColour;
        var rarity = facts.Rarity ?? string.Empty;
        return new TradingCardLook(
            colour.Hue,
            colour.Tone,
            Find(game.Frames, rarity) ?? game.OtherFrame,
            Find(game.Foils, rarity) ?? game.OtherFoil);
    }

    /// <summary>The value of the longest name that the rarity holds: "Prismatic Secret Rare" finds "Prismatic" before "Secret".</summary>
    private static T? Find<T>(Dictionary<string, T> values, string rarity)
        where T : struct => values
            .Where(entry => rarity.Contains(entry.Key, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(entry => entry.Key.Length)
            .Select(entry => (T?)entry.Value)
            .FirstOrDefault();

    private static CardFacts? Read(string? attributesJson)
    {
        try
        {
            return GameAttributeSerializer.Deserialize<CardFacts>(attributesJson);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>The attributes every card game writes under the same names.</summary>
    private sealed record CardFacts(string? CardName, string? Number, string? SetName, string? Rarity, string? CardType);
}
