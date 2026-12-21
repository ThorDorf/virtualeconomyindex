using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Web.Pages.ItemLists.List;

/// <summary>The <c>price-to</c> filter.</summary>
public sealed class PriceToFilterDefinition(IStringLocalizer<ItemListText> text) : PriceFilterDefinition(text)
{
    public override string ParameterName => "price-to";

    public override int Order => 30;

    protected override string LabelKey => "PriceToLabel";

    protected override ItemListFilter Apply(ItemListFilter filter, decimal amount) => filter with { MaximumPrice = amount };
}
