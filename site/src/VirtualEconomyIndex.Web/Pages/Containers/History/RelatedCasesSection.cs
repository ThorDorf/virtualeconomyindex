using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemGrid;
using VirtualEconomyIndex.Web.Pages.Containers.Case;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.LinkModules;

namespace VirtualEconomyIndex.Web.Pages.Containers.History;

/// <summary>
/// The cases with the nearest release dates as picture cards (task WEB-029 step 5), so that the page ends with somewhere to go
/// next. The number of cards is <c>LinkModules:Maximums</c> of the search playbook, section 6.2.
/// </summary>
public sealed class RelatedCasesSection(
    IContainerListQuery containerListQuery,
    ILinkModuleBuilder linkModules,
    IDisplayFormatter formatter,
    IOptions<CasePageOptions> options,
    IStringLocalizer<RelatedCasesSection> text) : IPageSection<CasePageContext>
{
    private const string LinkModulePageType = "Case";
    private const string LinkModuleName = "RelatedCases";

    public int Order => 1200;

    public string PartialPath => "~/Pages/Containers/History/_RelatedCases.cshtml";

    public async ValueTask<object?> BuildModelAsync(CasePageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var page = context.Container;
        var list = await containerListQuery.GetAsync(
            page.Game.Slug,
            ContainerListSort.ReleasedOnDescending,
            new PagedRequest(1, options.Value.RelatedCaseCandidates),
            cancellationToken);

        // A case without a price has no page yet, so it is not offered.
        var candidates = (list?.Containers ?? [])
            .Where(candidate => candidate.ReferencePrice is not null && candidate.ContainerType == page.Container.ContainerType)
            .ToDictionary(candidate => CasePageBodyBuilder.CasePath(page.Game.Slug, candidate.Slug), StringComparer.Ordinal);

        var links = linkModules.Build(
            LinkModulePageType,
            LinkModuleName,
            CasePageBodyBuilder.CasePath(page.Game.Slug, page.Container.Slug),
            candidates.OrderBy(candidate => DaysBetween(candidate.Value.ReleasedOn, page.Container.ReleasedOn))
                .ThenBy(candidate => candidate.Value.ItemName, StringComparer.Ordinal)
                .Select(candidate => new LinkCandidate(candidate.Value.ItemName, candidate.Key, IndexState.NoIndex)));

        return links is null
            ? null
            : new RelatedCasesModel(page.Game.Slug, text["Heading"].Value, [.. links.Entries.Select(entry => ToCard(entry, candidates[entry.Path]))]);
    }

    private ItemGridEntry ToCard(LinkModuleEntry entry, ContainerListContainerReadModel related) => new(
        entry.Text,
        entry.Path,
        related.ImageSourceUrl,
        related.ReferencePrice?.Amount,
        related.ChangePercent7Days,
        Note: related.ExpectedValue is { } value ? text["Contents", formatter.FormatPrice(value)].Value : null);

    /// <summary>The distance between two release dates; an unknown date comes last.</summary>
    private static int DaysBetween(DateOnly? first, DateOnly? second) =>
        first is { } one && second is { } other ? Math.Abs(one.DayNumber - other.DayNumber) : int.MaxValue;
}

/// <summary>The model of <c>_RelatedCases.cshtml</c>.</summary>
public sealed record RelatedCasesModel(string GameSlug, string Heading, IReadOnlyList<ItemGridEntry> Cases);
