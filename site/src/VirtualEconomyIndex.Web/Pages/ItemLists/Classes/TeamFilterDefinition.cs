using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Pages.ItemLists.List;

namespace VirtualEconomyIndex.Web.Pages.ItemLists.Classes;

/// <summary>The <c>team</c> filter: the stickers with the logo of one team.</summary>
public sealed class TeamFilterDefinition(IOptions<ClassListOptions> options, IStringLocalizer<ClassListText> text)
    : NamePartFilterDefinition(options.Value.StickerCategoryPath, options.Value.Teams, text)
{
    public override string ParameterName => "team";

    public override int Order => 2;

    public override ItemListFilterControl Control => ItemListFilterControl.Pictures;

    protected override ItemListFilter Apply(ItemListFilter filter, string name) => filter with { NameSubject = name };
}
