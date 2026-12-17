namespace VirtualEconomyIndex.Domain.UrlRedirects;

/// <summary>
/// One row of <c>url_redirects</c> as the resolver sees it (decision URL-5).
/// </summary>
/// <param name="FromPath">The released path that no longer answers directly, with leading and trailing slash.</param>
/// <param name="ToPath">The target of a 301; <see langword="null"/> for a 410.</param>
/// <param name="StatusCode">301 (moved permanently) or 410 (gone, with a null target).</param>
public sealed record RedirectRule(string FromPath, string? ToPath, short StatusCode);
