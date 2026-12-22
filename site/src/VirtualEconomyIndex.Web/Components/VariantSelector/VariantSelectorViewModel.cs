using Microsoft.AspNetCore.Html;

namespace VirtualEconomyIndex.Web.Components.VariantSelector;

/// <summary>The values the VariantSelector markup is written from; every value is resolved by <see cref="VariantSelectorViewComponent"/>.</summary>
/// <param name="Caption">The caption of both tables.</param>
/// <param name="CornerHeader">The visually hidden header of the first column of the quality-by-exterior table.</param>
/// <param name="StackedCornerHeader">The visually hidden header of the first column of the stacked table.</param>
/// <param name="NotAvailableLabel">The accessible name of an unavailable cell.</param>
/// <param name="MissingValue">The markup of a missing price.</param>
/// <param name="ExteriorHeaders">The five exterior names, the column headers of the first table.</param>
/// <param name="QualityRows">One row for each quality that has a variant, with five cells each.</param>
/// <param name="QualityHeaders">The qualities present, the column headers of the stacked table.</param>
/// <param name="ExteriorRows">One row for each exterior, with one cell for each present quality (the transposed table).</param>
/// <param name="CurrentValue">The aria-current value of the marked variant.</param>
public sealed record VariantSelectorViewModel(
    string Caption,
    string CornerHeader,
    string StackedCornerHeader,
    string NotAvailableLabel,
    IHtmlContent MissingValue,
    IReadOnlyList<string> ExteriorHeaders,
    IReadOnlyList<VariantSelectorRowModel> QualityRows,
    IReadOnlyList<string> QualityHeaders,
    IReadOnlyList<VariantSelectorRowModel> ExteriorRows,
    string CurrentValue);
