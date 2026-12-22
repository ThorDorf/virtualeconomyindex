using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Web.Pages.ItemLists.Classes;

/// <summary>The <c>finish</c> filter: the finish of a sticker, such as holo or foil.</summary>
public sealed class FinishFilterDefinition(IOptions<ClassListOptions> options, IStringLocalizer<ClassListText> text)
    : NamePartFilterDefinition(options.Value.StickerCategoryPath, options.Value.Finishes, text)
{
    public override string ParameterName => "finish";

    public override int Order => 3;

    protected override ItemListFilter Apply(ItemListFilter filter, string name) => filter with { NameFinish = name };
}
