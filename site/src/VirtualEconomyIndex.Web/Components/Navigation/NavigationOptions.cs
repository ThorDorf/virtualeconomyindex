using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Components.Navigation;

/// <summary>The <c>Navigation</c> configuration section.</summary>
public sealed class NavigationOptions
{
    public const string SectionName = "Navigation";

    /// <summary>How long the merged entry list is kept before the providers are called again (architecture section 2.3: 600 seconds).</summary>
    [Range(1, 86400)]
    public int CacheSeconds { get; set; } = 600;
}
