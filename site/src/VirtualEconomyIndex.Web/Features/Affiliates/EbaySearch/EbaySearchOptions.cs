namespace VirtualEconomyIndex.Web.Features.Affiliates.EbaySearch;

/// <summary>The section <c>EbaySearch</c>: the link from a card page to the same card on eBay, through the eBay Partner Network.</summary>
public sealed class EbaySearchOptions
{
    public const string SectionName = "EbaySearch";

    /// <summary>The number of our campaign at the eBay Partner Network. Public, not a secret. Without it no page has the link.</summary>
    public string CampaignIdentifier { get; set; } = string.Empty;

    /// <summary>The address of the search, with <c>{query}</c>, <c>{campaign}</c> and <c>{page}</c>, the game and kind of page that eBay's report names beside each sale. It leads straight to eBay: the network forbids links that hide where a visitor comes from.</summary>
    public string UrlTemplate { get; set; } = string.Empty;

    /// <summary>The slugs of the games whose items are sold on eBay.</summary>
    public IReadOnlyList<string> Games { get; set; } = [];

    /// <summary>The words sellers use for a game, by its slug. They go before the name of a set or a kind of box.</summary>
    public IReadOnlyDictionary<string, string> GameWords { get; set; } = new Dictionary<string, string>(StringComparer.Ordinal);

    /// <summary>The words sellers use for a kind of box, by the path of its list, such as "elite trainer box" for "elite-trainer-boxes". Any other list is searched by its name.</summary>
    public IReadOnlyDictionary<string, string> CategoryWords { get; set; } = new Dictionary<string, string>(StringComparer.Ordinal);
}
