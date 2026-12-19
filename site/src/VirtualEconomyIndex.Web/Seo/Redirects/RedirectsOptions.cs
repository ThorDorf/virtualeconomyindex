using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Seo.Redirects;

/// <summary>The <c>Redirects</c> configuration section, with its defaults in <c>Configuration/Web.SeoRedirects.json</c>.</summary>
public sealed class RedirectsOptions
{
    public const string SectionName = "Redirects";

    /// <summary>Seconds after which the cached redirect table is read again from the redirects query.</summary>
    [Range(1, int.MaxValue)]
    public int CacheSeconds { get; set; } = 300;
}
