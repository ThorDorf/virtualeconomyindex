namespace VirtualEconomyIndex.Web.Pages.Play.MySteamItems;

public static class MySteamItemsPaths
{
    public const string Page = "/my-steam-items/";
    public const string ExamplePicture = Page + "example.png";
    public const string PictureRoute = Page + "{token}.png";

    public const string PlaceRoute = Page + "{token}.json";

    public static string Place(string token) => $"{Page}{token}.json";

    public static string Picture(string token) => $"{Page}{token}.png";
}
