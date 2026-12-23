using Microsoft.AspNetCore.Html;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Components.DataTable;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Pages.Containers.Case;

namespace VirtualEconomyIndex.Web.Features.Content.TableShortCodes;

/// <summary><c>{{table:case-prices:active|discontinued|all}}</c>: the reference price of every priced case, highest first. A period no case has a change over yet gets no column.</summary>
public sealed class CasePricesTableSource(IContainerListQuery containerListQuery, TableBlockFactory table) : ITableShortCodeSource
{
    public string Key => "case-prices";

    public async ValueTask<TableBlockViewModel?> BuildAsync(IReadOnlyList<string> arguments, ShortCodeContext context, CancellationToken cancellationToken)
    {
        if (arguments.Count != 1 || arguments[0] is not ("active" or "discontinued" or "all"))
        {
            return null;
        }

        ItemStatus? status = arguments[0] switch
        {
            "active" => ItemStatus.Active,
            "discontinued" => ItemStatus.Discontinued,
            _ => null,
        };
        var gameSlug = table.GameSlug(context);
        var list = await containerListQuery.GetAsync(
            gameSlug, ContainerListSort.PriceDescending, new PagedRequest(1, CaseReturnsTableSource.ContainerPageSize), cancellationToken);
        var cases = (list?.Containers ?? [])
            .Where(container => container.ContainerType == ContainerType.Case
                && container.ReferencePrice is not null
                && (status is null || container.Status == status))
            .Take(table.Options.MaximumRowCount)
            .ToList();
        List<ColumnDefinition> columns = [table.TextColumn("Case"), table.NumberColumn("ReferencePrice")];
        if (cases.Exists(container => container.ChangePercent7Days is not null))
        {
            columns.Add(table.NumberColumn("Change7Days", priority: 2));
        }

        if (cases.Exists(container => container.ChangePercent30Days is not null))
        {
            columns.Add(table.NumberColumn("Change30Days"));
        }

        return new TableBlockViewModel(
            table.Text("CasePricesCaption"),
            columns,
            [.. cases.Select(RowOf)],
            table.SourceNote("ReferencePriceSource", cases.Select(container => container.ReferencePrice?.ObservedAtUtc)));

        DataTableRow RowOf(ContainerListContainerReadModel container)
        {
            (string Key, IHtmlContent Html)[] cells =
            [
                ("Case", table.Link(container.ItemName, CasePageBodyBuilder.CasePath(gameSlug, container.Slug))),
                ("ReferencePrice", table.Money(container.ReferencePrice)),
                ("Change7Days", table.Change(container.ChangePercent7Days)),
                ("Change30Days", table.Change(container.ChangePercent30Days)),
            ];
            return TableBlockFactory.Row(table.IsStale(container.ReferencePrice), [.. cells.Where(cell => columns.Exists(column => column.Key == cell.Key))]);
        }
    }
}
