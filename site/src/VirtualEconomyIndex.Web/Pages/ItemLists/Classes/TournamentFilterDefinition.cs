using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Web.Pages.ItemLists.Classes;

/// <summary>The <c>tournament</c> filter: the tournament a sticker was made for.</summary>
public sealed class TournamentFilterDefinition(IOptions<ClassListOptions> options, IStringLocalizer<ClassListText> text)
    : NamePartFilterDefinition(options.Value.StickerCategoryPath, options.Value.Tournaments, text)
{
    public override string ParameterName => "tournament";

    public override int Order => 1;

    protected override ItemListFilter Apply(ItemListFilter filter, string name) => filter with { NameEnding = name };
}
