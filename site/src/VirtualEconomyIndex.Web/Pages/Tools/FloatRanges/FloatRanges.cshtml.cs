using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Calculators.FloatRange;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Domain.Slugs;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Seo;

namespace VirtualEconomyIndex.Web.Pages.Tools.FloatRanges;

/// <summary>
/// <c>/{gameSlug}/tools/float-ranges/</c>: the exteriors of a float range and of one float (task TLS-008), or those of one item with
/// the reference price of each (task TLS-013).
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Tool)]
public sealed class FloatRangesModel(ToolPageContext context, IItemPageQuery itemPageQuery, IDisplayFormatter formatter) : ToolPageModel(context)
{
    public const string Slug = "float-ranges";
    public const string ItemField = "item";

    private const int MaximumItemTextLength = 80;

    public override string ToolSlug => Slug;

    [BindProperty(SupportsGet = true, Name = ItemField)]
    public string? Item { get; set; }

    [BindProperty(SupportsGet = true, Name = "minimum")]
    [DisplayFormat(ConvertEmptyStringToNull = false)]
    public string? Minimum { get; set; }

    [BindProperty(SupportsGet = true, Name = "maximum")]
    [DisplayFormat(ConvertEmptyStringToNull = false)]
    public string? Maximum { get; set; }

    [BindProperty(SupportsGet = true, Name = "float")]
    public string? FloatText { get; set; }

    /// <summary>The chosen item, whose range replaces the entered one; null when none was chosen or it is unknown.</summary>
    public ItemPageReadModel? ChosenItem { get; private set; }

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
        if (!string.IsNullOrWhiteSpace(Item))
        {
            await ChooseItemAsync(Item.Trim(), cancellationToken);
            if (ChosenItem is null)
            {
                AddFieldError(ItemField, "ItemUnknown");
                return Page();
            }
        }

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

    /// <summary>The reference price of the version with this exterior that is neither StatTrak nor Souvenir; null when it has none.</summary>
    public PriceReadModel? PriceOf(WearBand band)
    {
        var exterior = Enum.Parse<Exterior>(band.ToString());
        return ChosenItem?.Variants
            .FirstOrDefault(variant => GameAttributeSerializer.Deserialize<CounterStrike2VariantAttributes>(variant.AttributesJson)
                is { IsStatTrak: false, IsSouvenir: false } attributes && attributes.Exterior == exterior)
            ?.ReferencePrice;
    }

    /// <summary>Takes the range of the item over into the two range fields.</summary>
    private async Task ChooseItemAsync(string name, CancellationToken cancellationToken)
    {
        var item = name.Length <= MaximumItemTextLength && ReadSlug(name) is { } slug
            ? await itemPageQuery.GetAsync(GameSlug, slug, cancellationToken)
            : null;
        if (item is null
            || item.IndexState == IndexState.Hidden
            || GameAttributeSerializer.Deserialize<CounterStrike2ItemAttributes>(item.Item.AttributesJson)
                is not { MinimumFloat: { } minimum, MaximumFloat: { } maximum }
            || minimum < FloatRangeCalculator.MinimumFloat || maximum > FloatRangeCalculator.MaximumFloat || minimum >= maximum)
        {
            return;
        }

        ChosenItem = item;
        Minimum = formatter.FormatFloatValue(minimum);
        Maximum = formatter.FormatFloatValue(maximum);
        Metadata.CacheTags.Add(CacheTags.Item(item.Item.Identifier));
        DescribePage(item.Variants.Max(variant => variant.ReferencePrice?.ObservedAtUtc));
    }

    /// <summary>The slug of a slug or a typed name, or null when the text holds nothing a slug can have.</summary>
    private static string? ReadSlug(string name)
    {
        try
        {
            return SlugGenerator.Generate(name, nameof(Item), 0).Value;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }
}
