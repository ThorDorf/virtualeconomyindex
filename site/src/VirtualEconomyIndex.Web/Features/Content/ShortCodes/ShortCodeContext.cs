namespace VirtualEconomyIndex.Web.Features.Content.ShortCodes;

/// <summary>Where a body is shown: the URL path of the page and, on a game page, the game slug.</summary>
public sealed record ShortCodeContext(string UrlPath, string? GameSlug);
