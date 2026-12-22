using System.Globalization;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.Provenance;

/// <summary>"Wear range" (task WEB-022 step 1): the lowest and highest float an item can have, and the exteriors that follow.</summary>
public sealed class WearRangeSection : IPageSection<ItemPageContext>
{
    private const string FloatFormat = "0.00";

    public int Order => 800;

    public string PartialPath => "~/Pages/Items/Provenance/_WearRange.cshtml";

    public ValueTask<object?> BuildModelAsync(ItemPageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var attributes = GameAttributeSerializer.Deserialize<CounterStrike2ItemAttributes>(context.Item.Item.AttributesJson);
        if (attributes is not { MinimumFloat: { } minimum, MaximumFloat: { } maximum }
            || minimum < 0m || maximum > 1m || minimum >= maximum)
        {
            return ValueTask.FromResult<object?>(null);
        }

        var exteriors = ExteriorFloatBands.ExteriorsInRange(minimum, maximum).Select(ExteriorFloatBands.GetLabel).ToList();
        return ValueTask.FromResult<object?>(new WearRangeModel(
            minimum.ToString(FloatFormat, CultureInfo.InvariantCulture),
            maximum.ToString(FloatFormat, CultureInfo.InvariantCulture),
            string.Join(", ", exteriors)));
    }
}

/// <summary>The model of <c>_WearRange.cshtml</c>.</summary>
public sealed record WearRangeModel(string MinimumText, string MaximumText, string ExteriorsText);
