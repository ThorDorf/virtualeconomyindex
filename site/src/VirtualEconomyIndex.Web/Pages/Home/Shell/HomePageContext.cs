using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Web.Pages.Home.Shell;

/// <summary>
/// The context record of the home page that section tasks implement <c>IPageSection&lt;HomePageContext&gt;</c> for
/// (convention W11 of <c>docs/tasks/WEB-pages.md</c>): the released games, as the game list read model returns them.
/// </summary>
public sealed record HomePageContext(IReadOnlyList<GameListEntryReadModel> Games);
