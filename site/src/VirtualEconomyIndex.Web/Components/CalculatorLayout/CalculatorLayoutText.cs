using Microsoft.Extensions.Localization;

namespace VirtualEconomyIndex.Web.Components.CalculatorLayout;

/// <summary>
/// The interface text of <c>Pages/Shared/_CalculatorLayout.cshtml</c>, read from <c>Resources/Pages/Shared/_CalculatorLayout.resx</c>.
/// </summary>
/// <remarks>
/// The host does not register <c>IViewLocalizer</c>, so the layout opens the resource by its embedded name, as
/// <c>GlossaryTermLayoutText</c> does.
/// </remarks>
public static class CalculatorLayoutText
{
    /// <summary>The embedded resource name of <c>Resources/Pages/Shared/_CalculatorLayout.resx</c>, without <c>.resources</c>.</summary>
    public const string BaseName = "VirtualEconomyIndex.Web.Resources.Pages.Shared._CalculatorLayout";

    /// <summary>Creates the localizer for the layout's resource file.</summary>
    public static IStringLocalizer Create(ILoggerFactory loggerFactory)
    {
        ArgumentNullException.ThrowIfNull(loggerFactory);

        var assembly = typeof(CalculatorLayoutText).Assembly;
        return new ResourceManagerStringLocalizer(
            new System.Resources.ResourceManager(BaseName, assembly),
            assembly,
            BaseName,
            new ResourceNamesCache(),
            loggerFactory.CreateLogger(typeof(CalculatorLayoutText)));
    }
}
