namespace VirtualEconomyIndex.Web.Pages.Search.Results;

/// <summary>
/// One result with a picture. <paramref name="Kind"/> is the quiet line under the title. <paramref name="Price"/> is in the
/// currency <paramref name="CurrencyCode"/> of the game, or in dollars where that is null.
/// </summary>
public sealed record SearchTile(string Title, string? Kind, string Url, string? ImageKey, decimal? Price, string? CurrencyCode, string Tint);
