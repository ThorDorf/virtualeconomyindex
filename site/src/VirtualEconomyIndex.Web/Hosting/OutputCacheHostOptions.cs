using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Hosting;

/// <summary>The size limit of the in-process output cache, <c>Caching:OutputCacheSizeLimitMegabytes</c> (architecture section 3.3).</summary>
public sealed class OutputCacheHostOptions
{
    public const string SectionName = "Caching";

    [Range(1, 1024)]
    public int OutputCacheSizeLimitMegabytes { get; set; } = 64;
}
