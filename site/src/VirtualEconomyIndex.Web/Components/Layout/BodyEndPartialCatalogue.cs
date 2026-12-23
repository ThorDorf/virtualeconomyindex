using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.Mvc.Razor.Compilation;

namespace VirtualEconomyIndex.Web.Components.Layout;

/// <summary>
/// The compiled views whose path starts with <see cref="PathPrefix"/>, in ordinal path order. Found once through the
/// <see cref="ViewsFeature"/> of the application parts, never by reading the disk, so a published site finds them too.
/// </summary>
public sealed class BodyEndPartialCatalogue
{
    /// <summary>Views below this path are rendered by <c>&lt;body-end-partials /&gt;</c>.</summary>
    public const string PathPrefix = "/Pages/Shared/BodyEnd/_";

    private readonly Lazy<IReadOnlyList<string>> viewPaths;

    public BodyEndPartialCatalogue(ApplicationPartManager applicationPartManager)
    {
        ArgumentNullException.ThrowIfNull(applicationPartManager);
        viewPaths = new Lazy<IReadOnlyList<string>>(() => FindViewPaths(applicationPartManager));
    }

    /// <summary>The application-relative paths of the views, for example <c>/Pages/Shared/BodyEnd/_AdvertisingLoader.cshtml</c>.</summary>
    public IReadOnlyList<string> ViewPaths => viewPaths.Value;

    private static List<string> FindViewPaths(ApplicationPartManager applicationPartManager)
    {
        var feature = new ViewsFeature();
        applicationPartManager.PopulateFeature(feature);
        return feature.ViewDescriptors
            .Select(descriptor => descriptor.RelativePath)
            .Where(path => path.StartsWith(PathPrefix, StringComparison.Ordinal))
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToList();
    }
}
