using System.Globalization;
using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.StoryShortCodes;

/// <summary>
/// <c>{{case-opening:case:figure}}</c>: one figure about opening a case, for the sentences around the blocks of
/// <see cref="CaseStoryShortCodeResolver"/>. A figure with a number of openings is written <c>{{case-opening:case:cost:100}}</c>.
/// </summary>
public sealed class CaseOpeningShortCodeResolver(
    CaseOpeningStory story,
    StoryPanelFactory panels,
    InlineValueHtml values,
    IOptions<InlineShortCodeOptions> options) : InlineShortCodeResolver("case-opening")
{
    protected override async ValueTask<IHtmlContent?> ResolveValueAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        if (invocation.Arguments.Count is not (2 or 3) || await story.GetAsync(GetGameSlug(context, options), invocation.Arguments[0], cancellationToken) is not { } facts)
        {
            return null;
        }

        var openings = 1;
        if (invocation.Arguments.Count == 3 && !CaseStoryShortCodeResolver.TryReadCount(invocation.Arguments[2], out openings))
        {
            return null;
        }

        var figure = invocation.Arguments[1] switch
        {
            "cost" => panels.Money(facts.OpeningCost * openings),
            "typical-value" => panels.Money(Typical(facts, openings).Sum(tier => tier.Sum(find => find.Price))),
            "without-red" => Math.Round(ShareWithoutRed(facts, openings) * 100d).ToString(CultureInfo.InvariantCulture),
            "knife-openings" => Math.Round(facts.OpeningsUntilRare).ToString(CultureInfo.InvariantCulture),
            "knife-cost" => panels.Money(facts.CostUntilRare),
            "knife-refund" => panels.Money(facts.RefundUntilRare),
            "knife-net" => panels.Money(facts.CostUntilRare - facts.RefundUntilRare),
            "knife-price" => panels.Money(facts.RareFind.Price),
            "key-cents" => Math.Round(facts.KeyPrice / facts.OpeningCost * 100m).ToString(CultureInfo.InvariantCulture),
            _ => null,
        };
        return figure is null ? null : values.Text(figure);
    }

    private static IReadOnlyList<IReadOnlyList<ContainerFind>> Typical(CaseOpeningFacts facts, int openings) => TypicalContainerOpenings.Find(facts.Tiers, openings);

    /// <summary>The share of people who get nothing of the rarest ordinary grade in this many openings.</summary>
    private static double ShareWithoutRed(CaseOpeningFacts facts, int openings) =>
        Math.Pow(1d - (double)facts.Tiers.Where((_, index) => index != facts.RareTierIndex).Min(tier => tier.Probability), openings);
}
