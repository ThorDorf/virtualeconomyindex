using System.Globalization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using VirtualEconomyIndex.Web.Components.StyleGuide;
using VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

namespace VirtualEconomyIndex.Web.Pages.StyleGuide;

/// <summary>The foundation page <c>/style-guide/tokens/</c>: every design token with its value read from <c>Styles/tokens/</c>.</summary>
[StyleGuidePage]
public sealed class TokensModel : PageModel
{
    private const string RemSuffix = "rem";

    public TokensModel(TokenCatalogue catalogue)
    {
        ArgumentNullException.ThrowIfNull(catalogue);
        Catalogue = catalogue;
    }

    public TokenCatalogue Catalogue { get; }

    /// <summary>The spacing steps with their pixel size; the pixel size is empty when <c>--spacing</c> is not written in <c>rem</c>.</summary>
    public IReadOnlyList<SpacingStepView> SpacingSteps => FoundationFixtures.SpacingSteps
        .Select(step => new SpacingStepView(step, PixelsOf(step)))
        .ToList();

    public void OnGet()
    {
    }

    /// <summary>A contrast ratio with two decimals and an invariant decimal point, or a dash when there is none.</summary>
    public static string FormatRatio(double? ratio) =>
        ratio is null ? "–" : ratio.Value.ToString("0.00", CultureInfo.InvariantCulture);

    private string PixelsOf(int step)
    {
        var unit = Catalogue.SpacingUnit;
        if (!unit.EndsWith(RemSuffix, StringComparison.Ordinal)
            || !double.TryParse(unit.AsSpan(0, unit.Length - RemSuffix.Length), NumberStyles.Float, CultureInfo.InvariantCulture, out var rem))
        {
            return string.Empty;
        }

        return (rem * FoundationFixtures.PixelsPerRem * step).ToString("0.##", CultureInfo.InvariantCulture);
    }

    /// <summary>One spacing step: the multiple of <c>--spacing</c> and its size in pixels.</summary>
    public sealed record SpacingStepView(int Step, string Pixels);
}
