using System.Text.RegularExpressions;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Features.Affiliates.Links;

namespace VirtualEconomyIndex.Web.Features.Affiliates.EbaySearch;

/// <summary>Makes the labelled link that searches eBay for one card or sealed product.</summary>
public sealed partial class EbaySearchLinkBuilder(IOptions<EbaySearchOptions> options, IStringLocalizer<Links.Links> localizer)
{
    /// <summary>The link, or null for a game that is not sold there and while we have no campaign.</summary>
    public OutboundMarketplaceLink? Build(string gameSlug, string itemName, string? attributesJson)
    {
        var settings = options.Value;
        if (settings.CampaignIdentifier.Length == 0 || !settings.Games.Contains(gameSlug, StringComparer.Ordinal))
        {
            return null;
        }

        var url = settings.UrlTemplate
            .Replace("{query}", Uri.EscapeDataString(SearchWords(itemName, attributesJson)), StringComparison.Ordinal)
            .Replace("{campaign}", Uri.EscapeDataString(settings.CampaignIdentifier), StringComparison.Ordinal);
        return new OutboundMarketplaceLink(url, true, OutboundMarketplaceLinkBuilder.AffiliateRelationship, localizer[OutboundMarketplaceLinkBuilder.AffiliateLabelKey].Value);
    }

    /// <summary>
    /// A card is found by its name and the number printed on it. eBay wants every word in the title of an offer, so the words sellers leave
    /// out, such as the set or our own remarks in brackets, would hide most offers.
    /// </summary>
    internal static string SearchWords(string itemName, string? attributesJson)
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

    [GeneratedRegex(@"\s+")]
    private static partial Regex RepeatedSpace();
}
