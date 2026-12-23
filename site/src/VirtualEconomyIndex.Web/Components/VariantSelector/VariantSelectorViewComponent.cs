using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Components.Formatting;

namespace VirtualEconomyIndex.Web.Components.VariantSelector;

/// <summary>
/// The table of prices by exterior and quality that links to every variant page (design document section 4.3, decision URL-2).
/// The server renders two tables, the second one transposed; the style sheet shows exactly one of them.
/// </summary>
public sealed class VariantSelectorViewComponent : ViewComponent
{
    private static readonly VariantExterior[] Exteriors = Enum.GetValues<VariantExterior>();

    private readonly IStringLocalizer<VariantSelectorViewComponent> localizer;
    private readonly IDisplayFormatter formatter;

    public VariantSelectorViewComponent(IStringLocalizer<VariantSelectorViewComponent> localizer, IDisplayFormatter formatter)
    {
        this.localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
        this.formatter = formatter ?? throw new ArgumentNullException(nameof(formatter));
    }

    /// <summary>Builds both tables.</summary>
    /// <param name="variants">The variants of the skin. Required. A quality without any variant gets no row.</param>
    /// <param name="currentVariant">The URL of the variant page the visitor is on; or the one the item page shows.</param>
    /// <param name="isVariantPage">False on the item page: the marked variant is the one shown, not the page itself.</param>
    public IViewComponentResult Invoke(IReadOnlyList<VariantCell> variants, string? currentVariant = null, bool isVariantPage = true)
    {
        ArgumentNullException.ThrowIfNull(variants);

        var byCombination = new Dictionary<(VariantQuality, VariantExterior), VariantCell>();
        foreach (var variant in variants)
        {
            ArgumentNullException.ThrowIfNull(variant);
            if (!byCombination.TryAdd((variant.Quality, variant.Exterior), variant))
            {
                throw new ArgumentException($"The variants list holds {variant.Quality} {variant.Exterior} twice.", nameof(variants));
            }
        }

        var qualities = Enum.GetValues<VariantQuality>()
            .Where(quality => Exteriors.Any(exterior => byCombination.ContainsKey((quality, exterior))))
            .ToArray();

        // Only the first matching cell is current, so each table has at most one aria-current element.
        var currentCombination = variants.Where(variant => variant.Shown).Select(variant => ((VariantQuality, VariantExterior)?)(variant.Quality, variant.Exterior)).FirstOrDefault()
            ?? FindCurrentCombination(variants, currentVariant);

        VariantSelectorCellModel BuildCell(VariantQuality quality, VariantExterior exterior)
        {
            if (!byCombination.TryGetValue((quality, exterior), out var variant) || !variant.Available)
            {
                return new VariantSelectorCellModel(Url: null, PriceText: null, IsCurrent: false);
            }

            var priceText = variant.Price is null ? null : formatter.FormatPrice(variant.Price);
            return new VariantSelectorCellModel(string.IsNullOrWhiteSpace(variant.Url) ? null : variant.Url, priceText, currentCombination == (quality, exterior));
        }

        var qualityRows = qualities
            .Select(quality => new VariantSelectorRowModel(
                QualityName(quality),
                Exteriors.Select(exterior => BuildCell(quality, exterior)).ToArray()))
            .ToArray();

        var exteriorRows = Exteriors
            .Select(exterior => new VariantSelectorRowModel(
                ExteriorName(exterior),
                qualities.Select(quality => BuildCell(quality, exterior)).ToArray()))
            .ToArray();

        var model = new VariantSelectorViewModel(
            localizer["Caption"].Value,
            localizer["QualityHeader"].Value,
            localizer["ExteriorHeader"].Value,
            localizer["NotAvailable"].Value,
            formatter.MissingValueHtml(),
            Exteriors.Select(ExteriorName).ToArray(),
            qualityRows,
            qualities.Select(QualityName).ToArray(),
            exteriorRows,
            isVariantPage ? "page" : "true");

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/VariantSelector/Default.cshtml", model);
    }

    private static (VariantQuality, VariantExterior)? FindCurrentCombination(IReadOnlyList<VariantCell> variants, string? currentVariant)
    {
        if (string.IsNullOrWhiteSpace(currentVariant))
        {
            return null;
        }

        var match = variants.FirstOrDefault(variant =>
            variant.Available && string.Equals(variant.Url, currentVariant, StringComparison.Ordinal));
        return match is null ? null : (match.Quality, match.Exterior);
    }

    private string ExteriorName(VariantExterior exterior) => localizer["Exterior" + exterior].Value;

    private string QualityName(VariantQuality quality) => localizer["Quality" + quality].Value;
}
