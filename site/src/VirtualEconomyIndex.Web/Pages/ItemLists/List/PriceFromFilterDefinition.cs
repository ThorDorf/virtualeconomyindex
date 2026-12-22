using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Web.Pages.ItemLists.List;

/// <summary>The <c>price-from</c> filter.</summary>
public sealed class PriceFromFilterDefinition(IStringLocalizer<ItemListText> text) : PriceFilterDefinition(text)
{
    public override string ParameterName => "price-from";

    public override int Order => 20;

    protected override string LabelKey => "PriceFromLabel";

    protected override ItemListFilter Apply(ItemListFilter filter, decimal amount) => filter with { MinimumPrice = amount };
}
