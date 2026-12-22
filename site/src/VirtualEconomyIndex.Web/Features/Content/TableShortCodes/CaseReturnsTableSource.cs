using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Pages.Containers.Case;

namespace VirtualEconomyIndex.Web.Features.Content.TableShortCodes;

/// <summary><c>{{table:case-returns}}</c>: expected value, opening cost and return of every valued case, highest return first.</summary>
public sealed class CaseReturnsTableSource(IContainerListQuery containerListQuery, TableBlockFactory table) : ITableShortCodeSource
{
    /// <summary>The list also holds capsules and packages, so the largest page is read and the cases are kept.</summary>
    internal const int ContainerPageSize = 500;

    public string Key => "case-returns";

    public async ValueTask<TableBlockViewModel?> BuildAsync(IReadOnlyList<string> arguments, ShortCodeContext context, CancellationToken cancellationToken)
    {
        if (arguments.Count != 0)
        {
            return null;
        }

        var gameSlug = table.GameSlug(context);
        var list = await containerListQuery.GetAsync(gameSlug, ContainerListSort.ReturnRatioDescending, new PagedRequest(1, ContainerPageSize), cancellationToken);
        var cases = (list?.Containers ?? [])
            .Where(container => container.ContainerType == ContainerType.Case && container.ReturnRatio is not null)
            .Take(table.Options.MaximumRowCount)
            .ToList();
        return new TableBlockViewModel(
            table.Text("CaseReturnsCaption"),
            [
                table.TextColumn("Case"),
                table.NumberColumn("ExpectedValue"),
                table.NumberColumn("OpeningCost", priority: 2),
                table.NumberColumn("Return"),
            ],
            [.. cases.Select(container => TableBlockFactory.Row(
                false,
                ("Case", table.Link(container.ItemName, CasePageBodyBuilder.CasePath(gameSlug, container.Slug))),
                ("ExpectedValue", table.Money(container.ExpectedValue)),
                ("OpeningCost", table.Money(container.OpeningCost)),
                ("Return", table.Ratio(container.ReturnRatio))))],
            table.SourceNote("CaseReturnsSource", cases.Max(container => container.ValuationDate)));
    }
}
