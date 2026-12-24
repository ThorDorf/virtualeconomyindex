using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.PrimeSets;

/// <summary>The way from a prime set to the page, with what this set did where it is one of those measured.</summary>
public sealed class PrimeSetItemSection(PrimeSetPrices prices, IStringLocalizer<WhenToSellPrimeSetModel> text) : IPageSection<ItemPageContext>
{
    private const string PrimeSetEnding = "-prime-set";

    /// <summary>Below the parts of the set.</summary>
    public int Order => 311;

    public string PartialPath => "~/Pages/PrimeSets/_PrimeSetLink.cshtml";

    public ValueTask<object?> BuildModelAsync(ItemPageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var item = context.Item;
        if (context.IsVariantPage || item.Game.Slug != WhenToSellPrimeSetModel.GameSlug || item.Item.Slug?.EndsWith(PrimeSetEnding, StringComparison.Ordinal) != true)
        {
            return ValueTask.FromResult<object?>(null);
        }

        var set = prices.Vaulted.FirstOrDefault(candidate => candidate.Slug == item.Item.Slug);
        return ValueTask.FromResult<object?>(new PrimeSetLink(
            item.Item.ImageSourceUrl,
            text["LinkText"].Value,
            set?.AfterThreeMonths is { } later
                ? text["LinkNote", WhenToSellPrimeSetModel.Whole(set.AtVaulting), WhenToSellPrimeSetModel.Whole(later)].Value
                : text["LinkNoteOfAll", prices.AfterThreeMonths.Rose, prices.AfterThreeMonths.Count].Value));
    }
}

/// <summary>The line that leads to the page.</summary>
public sealed record PrimeSetLink(string? Picture, string Name, string Note);
