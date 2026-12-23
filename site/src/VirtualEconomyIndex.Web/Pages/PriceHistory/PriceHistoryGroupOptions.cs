namespace VirtualEconomyIndex.Web.Pages.PriceHistory;

/// <summary>Items that belong together. The slug is the address and, with <c>Group.</c> before it, the key of the name.</summary>
public sealed class PriceHistoryGroupOptions
{
    public string Slug { get; set; } = string.Empty;

    /// <summary>The names exactly as in the game.</summary>
    public List<string> Items { get; } = [];
}
