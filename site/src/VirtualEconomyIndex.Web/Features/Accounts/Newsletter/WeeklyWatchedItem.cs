namespace VirtualEconomyIndex.Web.Features.Accounts.Newsletter;

/// <summary>An item on the watchlist of a reader, with its week.</summary>
public sealed record WeeklyWatchedItem(string Name, string? VersionLabel, string PagePath, string? ImageSourceUrl, string GameSlug, string CurrencyCode, decimal Price, decimal ChangePercent);
