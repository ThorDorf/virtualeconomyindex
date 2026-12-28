namespace VirtualEconomyIndex.Web.Pages.Games.Hub;

/// <summary>An item on the start page of a game.</summary>
/// <param name="Name">Its name, in words: "AK-47 Redline".</param>
/// <param name="Detail">The variant the price belongs to, or null.</param>
/// <param name="Path">Its page.</param>
/// <param name="ImageKey">Its real picture, or null.</param>
/// <param name="PriceText">The price now.</param>
/// <param name="ChangePercent">The change over the period of the list, or null when there is nothing worth telling.</param>
public sealed record GameHubItem(string Name, string? Detail, string Path, string? ImageKey, string PriceText, decimal? ChangePercent)
{
    /// <summary>The price as the picture of a link prints it.</summary>
    public required string CardPriceText { get; init; }

    /// <summary>The game whose colour stands behind the picture on a page of several games; null on the pages of the game.</summary>
    public string? GameSlug { get; init; }
}
