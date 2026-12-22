using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using VirtualEconomyIndex.Domain.Calculators.FloatRange;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Seo;

namespace VirtualEconomyIndex.Web.Pages.Tools.FloatRanges;

/// <summary><c>/{gameSlug}/tools/float-ranges/</c>: the exteriors of a float range and of one float (task TLS-008).</summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Tool)]
public sealed class FloatRangesModel(ToolPageContext context, IDisplayFormatter formatter) : ToolPageModel(context)
{
    public const string Slug = "float-ranges";

    public override string ToolSlug => Slug;

    [BindProperty(SupportsGet = true, Name = "minimum")]
    [DisplayFormat(ConvertEmptyStringToNull = false)]
    public string? Minimum { get; set; }

    [BindProperty(SupportsGet = true, Name = "maximum")]
    [DisplayFormat(ConvertEmptyStringToNull = false)]
    public string? Maximum { get; set; }

    [BindProperty(SupportsGet = true, Name = "float")]
    public string? FloatText { get; set; }

    public decimal MinimumFloat { get; private set; }

    public decimal MaximumFloat { get; private set; }

    /// <summary>The exteriors of the entered range; empty when an input is wrong.</summary>
    public IReadOnlyList<WearBandInterval> Intervals { get; private set; } = [];

    /// <summary>The entered float, or null when none was entered or an input is wrong.</summary>
    public decimal? FloatValue { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (await PrepareToolPageAsync(cancellationToken) is { } notFound)
        {
            return notFound;
        }

        DescribePage();
        Minimum ??= "0.00";
        Maximum ??= "1.00";

        var isMinimumValid = ToolInputReader.TryReadFloat(Minimum, out var minimum) && minimum < FloatRangeCalculator.MaximumFloat;
        if (!isMinimumValid)
        {
            AddFieldError("minimum", "MinimumInvalid");
        }

        if (!ToolInputReader.TryReadFloat(Maximum, out var maximum) || (isMinimumValid && maximum <= minimum))
        {
            AddFieldError("maximum", "MaximumInvalid");
        }

        if (HasFieldErrors)
        {
            return Page();
        }

        decimal? floatValue = null;
        if (!string.IsNullOrWhiteSpace(FloatText))
        {
            if (!ToolInputReader.TryReadFloat(FloatText, out var value) || !FloatRangeCalculator.IsWithinRange(value, minimum, maximum))
            {
                AddFieldError("float", "FloatInvalid", formatter.FormatFloatValue(minimum), formatter.FormatFloatValue(maximum));
                return Page();
            }

            floatValue = value;
        }

        MinimumFloat = minimum;
        MaximumFloat = maximum;
        FloatValue = floatValue;
        Intervals = FloatRangeCalculator.GetIntervals(minimum, maximum);
        return Page();
    }
}
