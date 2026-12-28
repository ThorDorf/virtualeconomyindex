namespace VirtualEconomyIndex.Web.Pages.FamousInventories;

public static class FamousInventoriesPaths
{
    public const string Page = "/inventories/";

    public static string Of(string slug) => $"{Page}{slug}/";
}
