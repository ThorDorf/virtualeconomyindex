using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.Formatting;

namespace VirtualEconomyIndex.Web.Pages.ItemLists.List;

/// <summary>The <c>price-to</c> filter.</summary>
public sealed class PriceToFilterDefinition(IStringLocalizer<ItemListText> text, IDisplayFormatter formatter) : PriceFilterDefinition(text, formatter)
{
    public const string Parameter = "price-to";

    public override string ParameterName => Parameter;

    public override int Order => 30;

    protected override string LabelKey => "PriceToLabel";

    protected override ItemListFilter Apply(ItemListFilter filter, decimal amount) => filter with { MaximumPrice = amount };
}
