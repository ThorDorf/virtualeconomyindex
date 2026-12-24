using System.Text.Json;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Features.Images;

namespace VirtualEconomyIndex.Web.Components.TradingCard;

/// <summary>Makes the drawn card of an item from its attributes and the looks in <see cref="TradingCardOptions"/>.</summary>
public sealed class TradingCardFactory(IOptions<TradingCardOptions> options, IItemImageUrlProvider imageUrls)
{
    /// <summary>The picture size for a browser that does not choose one itself.</summary>
    private const int PictureSize = 512;

    /// <summary>Whether the items of the game are drawn as cards.</summary>
    public bool DrawsCardsOf(string gameSlug) => options.Value.Games.ContainsKey(gameSlug);

    /// <summary>The card, or null when the game draws none or the item is no card, such as a booster box.</summary>
    /// <param name="gameSlug">The game.</param>
    /// <param name="attributesJson">The <c>items.attributes</c> of the item.</param>
    /// <param name="dailyCloses">The closes to draw, oldest first.</param>
    /// <param name="url">The page the card leads to, or null for a card that is no link.</param>
    /// <param name="itemName">The name of the item, for a game that shows pictures.</param>
    /// <param name="imageSourceUrl">The <c>items.image_source_url</c>, for a game that shows pictures.</param>
    public TradingCardContent? Create(
        string gameSlug, string? attributesJson, IReadOnlyList<decimal> dailyCloses, string? url = null, string? itemName = null, string? imageSourceUrl = null)
    {
        if (!options.Value.Games.TryGetValue(gameSlug, out var game) || Read(attributesJson) is not { SealedKind: null } facts)
        {
            return null;
        }

        if (game.ShowsPictures)
        {
            return itemName is not null && PictureOf(imageSourceUrl) is { } picture
                ? new TradingCardContent(itemName, null, null, null, dailyCloses, LookOf(facts, game), url) { Picture = picture }
                : null;
        }

        if (facts.CardName is not { } fullName)
        {
            return null;
        }

        var (name, edition) = SplitName(fullName);
        return new TradingCardContent(name, edition, facts.Number, facts.SetName, dailyCloses, LookOf(facts, game), url);
    }

    /// <summary>The colour of the card, also of one without a picture; null when the item is no card.</summary>
    public TradingCardLook? FindLook(string gameSlug, string? attributesJson) =>
        options.Value.Games.TryGetValue(gameSlug, out var game) && Read(attributesJson) is { SealedKind: null } facts && (game.ShowsPictures || facts.CardName is not null)
            ? LookOf(facts, game)
            : null;

    /// <summary>"Umbreon VMAX (Alternate Art Secret)" is the name and, below it, the edition.</summary>
    internal static (string Name, string? Edition) SplitName(string fullName)
    {
        var start = fullName.IndexOf(" (", StringComparison.Ordinal);
        return start > 0 && fullName.EndsWith(')')
            ? (fullName[..start], fullName[(start + 2)..^1].Replace(") (", ", ", StringComparison.Ordinal))
            : (fullName, null);
    }

    private TradingCardPicture? PictureOf(string? imageSourceUrl) =>
        imageUrls.GetUrl(imageSourceUrl, PictureSize) is { } url && imageUrls.GetCardSourceSet(imageSourceUrl) is { } sourceSet
            ? new TradingCardPicture(url, sourceSet)
            : null;

    private static TradingCardLook LookOf(CardFacts facts, TradingCardGameOptions game)
    {
        // The whole kind, such as "Normal Monster", wins before its first known word. Magic names the colours of a card instead.
        var kind = facts.CardType ?? facts.Colours switch
        {
            null or [] => string.Empty,
            [var only] => only,
            _ => TradingCardGameOptions.SeveralColours,
        };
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
    private sealed record CardFacts(string? CardName, string? Number, string? SetName, string? Rarity, string? CardType, IReadOnlyList<string>? Colours, string? SealedKind);
}
