using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.Formatting;

namespace VirtualEconomyIndex.Web.Pages.ItemLists.List;

/// <summary>The <c>price-from</c> filter.</summary>
public sealed class PriceFromFilterDefinition(IStringLocalizer<ItemListText> text, IDisplayFormatter formatter) : PriceFilterDefinition(text, formatter)
{
    public const string Parameter = "price-from";

    public override string ParameterName => Parameter;

    public override int Order => 20;

    protected override string LabelKey => "PriceFromLabel";

    protected override ItemListFilter Apply(ItemListFilter filter, decimal amount) => filter with { MinimumPrice = amount };
}
