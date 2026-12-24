using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Pages.ItemLists.List;

namespace VirtualEconomyIndex.Web.Pages.ItemLists.Classes;

/// <summary>The <c>faction</c> filter: the group an agent belongs to.</summary>
public sealed class FactionFilterDefinition(IOptions<ClassListOptions> options, IStringLocalizer<ClassListText> text)
    : NamePartFilterDefinition(options.Value.AgentCategoryPath, options.Value.Factions, text)
{
    public override string ParameterName => "faction";

    public override int Order => 1;

    public override ItemListFilterControl Control => ItemListFilterControl.Pictures;

    protected override ItemListFilter Apply(ItemListFilter filter, string name) => filter with { NameEnding = name };
}
