using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.DataTable;
using VirtualEconomyIndex.Web.Components.Pagination;
using VirtualEconomyIndex.Web.Seo.LinkModules;

namespace VirtualEconomyIndex.Web.Pages.ItemLists.List;

/// <summary>The model of <c>_ItemListBody.cshtml</c>.</summary>
public sealed record ItemListBodyModel(
    ItemListRequest Request,
    string BarePath,
    IReadOnlyList<BreadcrumbItem> Breadcrumb,
    string Heading,
    string Introduction,
    DateTime? DataUpdatedAtUtc,
    IReadOnlyList<ItemListItemReadModel> Rows,
    IReadOnlyList<ColumnDefinition> Columns,
    PaginationModel Pagination,
    IReadOnlyList<string> Summary,
    LinkModule? RelatedGroups,
    LinkModule? Tools,
    string ParentListPath);
