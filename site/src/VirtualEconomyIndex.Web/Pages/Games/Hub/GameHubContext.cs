using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Web.Pages.Games.Hub;

/// <summary>
/// What every hosted section of the game hub is built from (task WEB-017, convention W11). Section tasks implement
/// <c>IPageSection&lt;GameHubContext&gt;</c>.
/// </summary>
public sealed record GameHubContext(GameHubReadModel Hub);
