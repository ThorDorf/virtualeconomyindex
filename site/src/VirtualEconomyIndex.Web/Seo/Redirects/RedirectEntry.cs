namespace VirtualEconomyIndex.Web.Seo.Redirects;

/// <summary>The final answer for one source path: a 301 to <see cref="ToPath"/>, or a 410 with no target.</summary>
/// <param name="ToPath">The final path of a 301; <see langword="null"/> for a 410.</param>
/// <param name="StatusCode">301 or 410.</param>
public sealed record RedirectEntry(string? ToPath, int StatusCode);
