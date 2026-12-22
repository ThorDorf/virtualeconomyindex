namespace VirtualEconomyIndex.Web.Pages.Games.Hub;

/// <summary>
/// The resource type of the hub's navigation labels. Only fixed labels have a resource; the name of a game or a category
/// is data, so it is passed as the key and the localizer returns an unknown key unchanged.
/// </summary>
public sealed class GameHubNavigation
{
    public const string ItemsKey = "Items";
}
