namespace VirtualEconomyIndex.Web.Pages.Company.Press;

public static class PressPaths
{
    public const string Press = "/press/";

    public static string Note(string noteSlug) => $"{Press}{noteSlug}/";
}
