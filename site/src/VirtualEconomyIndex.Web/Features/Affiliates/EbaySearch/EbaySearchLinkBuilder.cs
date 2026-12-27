using System.Text.RegularExpressions;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Features.Affiliates.Links;

namespace VirtualEconomyIndex.Web.Features.Affiliates.EbaySearch;

/// <summary>Makes the labelled link that searches eBay for one card or sealed product.</summary>
public sealed partial class EbaySearchLinkBuilder(IOptions<EbaySearchOptions> options, IStringLocalizer<Links.Links> localizer)
{
    /// <summary>False for a game that is not sold there, and for every game while we have no campaign.</summary>
    public bool IsSoldThere(string gameSlug) =>
        options.Value.CampaignIdentifier.Length > 0 && options.Value.Games.Contains(gameSlug, StringComparer.Ordinal);

    /// <summary>The link, or null for a game that is not sold there and while we have no campaign.</summary>
    public OutboundMarketplaceLink? Build(string gameSlug, string itemName, string? attributesJson)
        => BuildSearch(gameSlug, "item", () => SearchWords(itemName, attributesJson));

    /// <summary>The link for a whole set or a kind of box, or null for a game that is not sold there and while we have no campaign.</summary>
    public OutboundMarketplaceLink? BuildForList(string gameSlug, string categoryPath, string name)
    {
        var settings = options.Value;
        return BuildSearch(gameSlug, "list", () =>
            $"{settings.GameWords.GetValueOrDefault(gameSlug)} {settings.CategoryWords.GetValueOrDefault(categoryPath) ?? Bracket().Replace(name, " ")}");
    }

    /// <summary>The link for every card of one name, such as "Charizard", or null for a game that is not sold there and while we have no campaign.</summary>
    /// <param name="gameSlug">The game.</param>
    /// <param name="pageKind">The kind of page the link stands on, as eBay's report shows it.</param>
    /// <param name="name">The name on the cards.</param>
    public OutboundMarketplaceLink? BuildForName(string gameSlug, string pageKind, string name) =>
        BuildSearch(gameSlug, pageKind, () => $"{options.Value.GameWords.GetValueOrDefault(gameSlug)} {Bracket().Replace(name, " ")}");

    private OutboundMarketplaceLink? BuildSearch(string gameSlug, string pageKind, Func<string> words)
    {
        if (!IsSoldThere(gameSlug))
        {
            return null;
        }

        var settings = options.Value;
        var url = settings.UrlTemplate
            .Replace("{query}", Uri.EscapeDataString(RepeatedSpace().Replace(words(), " ").Trim()), StringComparison.Ordinal)
            .Replace("{campaign}", Uri.EscapeDataString(settings.CampaignIdentifier), StringComparison.Ordinal)
            .Replace("{page}", Uri.EscapeDataString($"{gameSlug}-{pageKind}"), StringComparison.Ordinal);
        return new OutboundMarketplaceLink(url, true, OutboundMarketplaceLinkBuilder.AffiliateRelationship, localizer[OutboundMarketplaceLinkBuilder.AffiliateLabelKey].Value);
    }

    /// <summary>
    /// A card is found by its name and the number printed on it. eBay wants every word in the title of an offer, so the words sellers leave
    /// out, such as the set or our own remarks in brackets, would hide most offers.
    /// </summary>
    private static string SearchWords(string itemName, string? attributesJson)
    {
        var isSealed = SealedTradingCardProduct.TryRead(attributesJson) is not null;
        var card = isSealed ? null : GameAttributeSerializer.Deserialize<PokemonCard>(attributesJson);
        var words = card is { CardName.Length: > 0, Number.Length: > 0 } ? card.CardName : itemName;
        var number = card is { CardName.Length: > 0, Number.Length: > 0 } ? " " + EitherNumber(card.Number) : string.Empty;
        return RepeatedSpace().Replace(Remark().Replace(words, " "), " ").Trim() + number;
    }

    /// <summary>Older cards have 32/144 printed where our source writes 032/144. Words in brackets with a comma mean "either" to eBay.</summary>
    private static string EitherNumber(string number)
    {
        var withoutZeros = number.TrimStart('0');
        return withoutZeros.Length == number.Length || !withoutZeros.Contains('/', StringComparison.Ordinal) || withoutZeros[0] == '/' ? number : $"({number},{withoutZeros})";
    }

    [GeneratedRegex(@"\([^)]*\)|[\[\]""]")]
    private static partial Regex Remark();

    /// <summary>"Base Set (Shadowless)" is searched as "Base Set Shadowless": to eBay, brackets mean a choice of words.</summary>
    [GeneratedRegex(@"[()\[\]""]")]
    private static partial Regex Bracket();

    [GeneratedRegex(@"\s+")]
    private static partial Regex RepeatedSpace();
}
