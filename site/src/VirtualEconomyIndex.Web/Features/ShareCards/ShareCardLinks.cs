namespace VirtualEconomyIndex.Web.Features.ShareCards;

/// <summary>
/// The address of the card a page names as its <c>og:image</c>, or null while <c>Features:ShareCards</c> is false. The page then
/// shows the picture of the whole site.
/// </summary>
public sealed class ShareCardLinks(IConfiguration configuration)
{
    public const string EnabledKey = "Features:ShareCards";

    public bool IsEnabled => configuration.GetValue<bool>(EnabledKey);

    public string? ForItem(string gameSlug, string itemSlug) => IsEnabled ? $"/images/share-cards/{gameSlug}/items/{itemSlug}.png" : null;

    public string? ForVariant(string gameSlug, string itemSlug, string variantSlug) => IsEnabled ? $"/images/share-cards/{gameSlug}/items/{itemSlug}/{variantSlug}.png" : null;

    public string? ForCase(string gameSlug, string containerSlug) => IsEnabled ? $"/images/share-cards/{gameSlug}/cases/{containerSlug}.png" : null;

    /// <summary>The card of a finished daily round; <paramref name="result"/> as <c>HigherOrLowerResult</c> writes it.</summary>
    public string? ForHigherOrLower(string gameSlug, string result) => IsEnabled ? $"/images/share-cards/{gameSlug}/higher-or-lower/{result}.png" : null;

    /// <summary>The card of a finished round of "This or that"; <paramref name="result"/> as <c>HigherOrLowerResult</c> writes it.</summary>
    public string? ForThisOrThat(string result) => IsEnabled ? $"/images/share-cards/this-or-that/{result}.png" : null;

    /// <summary>The card of a finished round of "One price is a lie"; <paramref name="result"/> as <c>HigherOrLowerResult</c> writes it.</summary>
    public string? ForOnePriceIsALie(string result) => IsEnabled ? $"/images/share-cards/one-price-is-a-lie/{result}.png" : null;

    /// <summary>The card of a finished round of "Trade offer"; <paramref name="result"/> as <c>HigherOrLowerResult</c> writes it.</summary>
    public string? ForTradeOffer(string result) => IsEnabled ? $"/images/share-cards/trade-offer/{result}.png" : null;

    /// <summary>The card of a page that shows items; <paramref name="pagePath"/> as "/osrs/live/".</summary>
    public string? ForPage(string pagePath)
    {
        ArgumentNullException.ThrowIfNull(pagePath);
        var name = pagePath.Trim('/');
        return IsEnabled ? $"{ShareCardPaths.PagePrefix}{(name.Length == 0 ? ShareCardPaths.HomeName : name)}{ShareCardPaths.PageEnding}" : null;
    }

    public string? ForIndex(string indexSlug) => IsEnabled ? $"/images/share-cards/indexes/{indexSlug}.png" : null;
}
