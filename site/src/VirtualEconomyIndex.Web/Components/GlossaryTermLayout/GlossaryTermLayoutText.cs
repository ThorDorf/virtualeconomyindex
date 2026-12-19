using Microsoft.Extensions.Localization;

namespace VirtualEconomyIndex.Web.Components.GlossaryTermLayout;

/// <summary>
/// The interface text of <c>Pages/Shared/_GlossaryTermLayout.cshtml</c>, read from <c>Resources/Pages/Shared/_GlossaryTermLayout.resx</c>.
/// </summary>
/// <remarks>
/// The host does not register <c>IViewLocalizer</c>, and a resource file named after a type would need a type named
/// <c>_GlossaryTermLayout</c> in the Razor namespace of the layout. The layout therefore asks for this localizer, which
/// opens the resource by its embedded name, the same way <c>SharedStringLocalizer</c> does for the shared layout.
/// </remarks>
public static class GlossaryTermLayoutText
{
    /// <summary>The embedded resource name of <c>Resources/Pages/Shared/_GlossaryTermLayout.resx</c>, without <c>.resources</c>.</summary>
    public const string BaseName = "VirtualEconomyIndex.Web.Resources.Pages.Shared._GlossaryTermLayout";

    /// <summary>Creates the localizer for the layout's resource file.</summary>
    public static IStringLocalizer Create(ILoggerFactory loggerFactory)
    {
        ArgumentNullException.ThrowIfNull(loggerFactory);

        var assembly = typeof(GlossaryTermLayoutText).Assembly;
        return new ResourceManagerStringLocalizer(
            new System.Resources.ResourceManager(BaseName, assembly),
            assembly,
            BaseName,
            new ResourceNamesCache(),
            loggerFactory.CreateLogger(typeof(GlossaryTermLayoutText)));
    }
}
