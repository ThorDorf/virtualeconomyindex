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

    public string? ForIndex(string indexSlug) => IsEnabled ? $"/images/share-cards/indexes/{indexSlug}.png" : null;
}
