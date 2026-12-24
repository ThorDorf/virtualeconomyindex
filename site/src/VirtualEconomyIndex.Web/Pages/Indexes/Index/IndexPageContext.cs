using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Web.Components.ChartRendering;

namespace VirtualEconomyIndex.Web.Pages.Indexes.Index;

/// <summary>
/// What every hosted section of the index page is built from (task WEB-040, convention W11). Section tasks implement
/// <c>IPageSection&lt;IndexPageContext&gt;</c>.
/// </summary>
public sealed record IndexPageContext(IndexPageReadModel Index, ChartRange Range);
