using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Components.Navigation;

/// <summary>The <c>Navigation</c> configuration section.</summary>
public sealed class NavigationOptions
{
    public const string SectionName = "Navigation";

    /// <summary>How long the merged entry list is kept before the providers are called again (architecture section 2.3: 600 seconds).</summary>
    [Range(1, 86400)]
    public int CacheSeconds { get; set; } = 600;

    /// <summary>
    /// How long no link target is looked up after a failed lookup, so that a page does not wait for an unreachable database
    /// once per link, and how long an entry list built meanwhile is kept.
    /// </summary>
    [Range(1, 300)]
    public int FailurePauseSeconds { get; set; } = 10;
}
