namespace VirtualEconomyIndex.Domain.UrlRedirects;

/// <summary>
/// The answer for a requested path: a 301 to the final path, or a 410 with no target.
/// </summary>
/// <param name="StatusCode">301 or 410.</param>
/// <param name="ToPath">The final path of a 301; <see langword="null"/> for a 410.</param>
public sealed record RedirectResolution(short StatusCode, string? ToPath);
