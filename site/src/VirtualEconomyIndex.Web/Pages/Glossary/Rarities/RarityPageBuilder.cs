using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.Breadcrumb;

namespace VirtualEconomyIndex.Web.Pages.Glossary.Rarities;

/// <summary>Builds the page of the glossary term that explains the colours of a skin.</summary>
public sealed class RarityPageBuilder(IRarityPriceQuery rarityPriceQuery, IOptions<RarityPageOptions> options, IStringLocalizer<RarityPage> text)
{
    public string Title => text["Title"].Value;

    public string Description => text["Description"].Value;

    /// <summary>The page, or null for any other term and while a colour has no price.</summary>
    public async Task<RarityPage?> BuildAsync(string termSlug, IReadOnlyList<BreadcrumbItem> trail, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (termSlug != settings.TermSlug)
        {
            return null;
        }

        var rarityKeys = settings.Steps.SelectMany(step => step.RarityKeys).Distinct(StringComparer.Ordinal).ToList();
        var skins = await rarityPriceQuery.GetAsync(settings.GameSlug, rarityKeys, settings.WearSlug, cancellationToken);
        var steps = settings.Steps.Select(step => BuildStep(step, skins)).OfType<RarityStep>().ToList();
        return steps.Count < settings.Steps.Count ? null : new RarityPage(trail, steps, FindSurprise(steps));
    }

    private RarityStep? BuildStep(RarityStepOptions step, IReadOnlyList<RarityPriceReadModel> skins)
    {
        // The query sorts by price, the cheapest first.
        var own = skins
            .Where(skin => step.RarityKeys.Contains(skin.RarityKey) && skin.ItemName.StartsWith(options.Value.SpecialItemPrefix, StringComparison.Ordinal) == step.IsSpecialItem)
            .ToList();
        if (own.FirstOrDefault(skin => skin.ItemSlug == step.ExampleItemSlug) is not { } example)
        {
            return null;
        }

        var linked = own.Where(skin => skin.ItemPagePath is not null).ToList();
        var isComparable = linked.Count >= options.Value.MinimumSkinCount;
        return new RarityStep(
            step.Key,
            step.Path,
            step.CaseOddsPercent,
            example,
            own[own.Count / 2].Price,
            isComparable ? linked[0] : null,
            isComparable ? linked[^1] : null);
    }

    /// <summary>The rarest colour whose cheapest skin costs less than the most expensive one of a colour as many steps below it as possible.</summary>
    private static RaritySurprise? FindSurprise(IReadOnlyList<RarityStep> steps) => (
            from rare in steps.Select((step, place) => (step, place))
            from common in steps.Select((step, place) => (step, place))
            where rare.place > common.place && rare.step.Cheapest is not null && common.step.MostExpensive is not null
                && rare.step.Cheapest.Price < common.step.MostExpensive.Price
            orderby rare.place - common.place descending, rare.place descending
            select new RaritySurprise(rare.step.Key, rare.step.Cheapest!, common.step.Key, common.step.MostExpensive!))
        .FirstOrDefault();
}
