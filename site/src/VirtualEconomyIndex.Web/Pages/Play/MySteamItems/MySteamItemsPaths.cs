namespace VirtualEconomyIndex.Web.Pages.Play.MySteamItems;

public static class MySteamItemsPaths
{
    public const string Page = "/my-steam-items/";
    public const string ExamplePicture = Page + "example.png";
    public const string ExampleLinkPicture = Page + "example-link.jpg";
    public const string PictureRoute = Page + "{code}.png";
    public const string LinkPictureRoute = Page + "{code}.jpg";

    public const string PlaceRoute = Page + "{token}.json";

    public static string Place(string token) => $"{Page}{token}.json";

    /// <summary>The page a friend opens.</summary>
    public static string Shared(string code) => $"{Page}{code}/";

    public static string Picture(string code) => $"{Page}{code}.png";

    /// <summary>The wide picture that a chat shows with the link.</summary>
    public static string LinkPicture(string code) => $"{Page}{code}.jpg";
}
