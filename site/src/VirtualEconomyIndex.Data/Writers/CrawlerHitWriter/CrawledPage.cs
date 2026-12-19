#pragma warning disable IDE0130 // Namespace is the project plus the area folder only (task convention 1).
namespace VirtualEconomyIndex.Data.Writers;
#pragma warning restore IDE0130

/// <summary>A page and the time a verified crawler last requested it.</summary>
/// <param name="UrlPath">The path without query string, as in <c>page_index_states.url_path</c>.</param>
/// <param name="CrawledAtUtc">The time of the request; cut to whole seconds when stored.</param>
public sealed record CrawledPage(string UrlPath, DateTime CrawledAtUtc);
