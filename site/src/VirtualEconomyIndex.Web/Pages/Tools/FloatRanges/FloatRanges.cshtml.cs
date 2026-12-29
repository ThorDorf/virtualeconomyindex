using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Calculators.FloatRange;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Seo;

namespace VirtualEconomyIndex.Web.Pages.Tools.FloatRanges;

/// <summary>
/// <c>/{gameSlug}/tools/float-ranges/</c>: the exteriors a skin can have, with the reference price of each, and the one a float
/// falls in (tasks TLS-008 and TLS-013).
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Tool)]
public sealed class FloatRangesModel(ToolPageContext context, IItemPageQuery itemPageQuery, ToolItemPicker itemPicker) : ToolPageModel(context)
{
    public const string Slug = "float-ranges";
    public const string FloatField = "float";

    /// <summary>The kinds of items that have a wear; the rifles come first.</summary>
    private static readonly string[] Groups = ["rifles", "knives", "gloves", "pistols", "smgs", "heavy"];

    public override string ToolSlug => Slug;

    /// <summary>The chosen skin, or null when it is unknown or has no float.</summary>
    public ItemPageReadModel? Item { get; private set; }

    public decimal MinimumFloat { get; private set; }

    public decimal MaximumFloat { get; private set; }

    public decimal FloatValue { get; private set; }

    /// <summary>The exteriors the skin can have; empty without a skin.</summary>
    public IReadOnlyList<WearBandInterval> Intervals { get; private set; } = [];

    /// <summary>The exterior the float falls in.</summary>
    public WearBandInterval? Interval { get; private set; }

    public ToolStrip? Strip { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (await PrepareToolPageAsync(cancellationToken) is { } notFound)
        {
            return notFound;
        }

        DescribePage();
        var asked = Request.Query[ToolItemPicker.ItemField].ToString();
        Choose(await itemPageQuery.FindAsync(GameSlug, asked.Length > 0 ? asked : Context.Cards.GetExampleItem(GameSlug, ToolSlug), cancellationToken));
        if (Item is null)
        {
            AddFieldError(ToolItemPicker.ItemField, "ItemUnknown");
        }

        if (Item is not null && Interval is not null)
        {
            await FindShopsAsync(Item, VariantOf(Item, Interval.WearBand), cancellationToken);
        }

        Strip = await itemPicker.GetStripAsync(new ToolItemChoice(GameSlug, Item?.Item.Slug, [], Groups), Request.Query, cancellationToken);
        return Page();
    }

    /// <summary>The reference price of the version with this exterior that is neither StatTrak nor Souvenir; null when it has none.</summary>
    public PriceReadModel? PriceOf(WearBand band) => Item is null ? null : PriceOf(Item, band);

    /// <summary>The same for any skin.</summary>
    internal static PriceReadModel? PriceOf(ItemPageReadModel item, WearBand band) => VariantOf(item, band)?.ReferencePrice;

    private static ItemPageVariantReadModel? VariantOf(ItemPageReadModel item, WearBand band) => item.Variants
        .FirstOrDefault(variant => GameAttributeSerializer.Deserialize<CounterStrike2VariantAttributes>(variant.AttributesJson)
            is { IsStatTrak: false, IsSouvenir: false, Exterior: { } exterior } && (int)exterior == (int)band);

    /// <summary>The same skin with a float in the middle of an exterior.</summary>
    public string AddressOf(WearBandInterval interval) => ToolItemPicker.Address(
        [new(ToolItemPicker.ItemField, Item!.Item.Slug), new(FloatField, ToolWearSlider.Text(Middle(interval)))]);

    private void Choose(ItemPageReadModel? item)
    {
        if (item is null
            || GameAttributeSerializer.Deserialize<CounterStrike2ItemAttributes>(item.Item.AttributesJson)
                is not { MinimumFloat: { } minimum, MaximumFloat: { } maximum }
            || minimum < FloatRangeCalculator.MinimumFloat || maximum > FloatRangeCalculator.MaximumFloat || minimum >= maximum)
        {
            return;
        }

        Item = item;
        (MinimumFloat, MaximumFloat) = (minimum, maximum);
        Intervals = FloatRangeCalculator.GetIntervals(minimum, maximum);

        // A float from another skin moves to the nearest end of this one.
        FloatValue = ToolInputReader.TryReadFloat(Request.Query[FloatField], out var value)
            ? Math.Clamp(value, minimum, maximum)
            : Middle(Intervals.FirstOrDefault(interval => PriceOf(interval.WearBand) is not null) ?? Intervals[0]);

        // A float on the upper end of the range can belong to the next exterior, which this skin does not have.
        Interval = Intervals.FirstOrDefault(interval => interval.WearBand == FloatRangeCalculator.GetWearBand(FloatValue)) ?? Intervals[^1];
        Metadata.CacheTags.Add(CacheTags.Item(item.Item.Identifier));
        DescribePage(item.Variants.Max(variant => variant.ReferencePrice?.ObservedAtUtc));
    }

    private static decimal Middle(WearBandInterval interval) => Math.Round((interval.LowerFloat + interval.UpperFloat) / 2m, 3);
}
