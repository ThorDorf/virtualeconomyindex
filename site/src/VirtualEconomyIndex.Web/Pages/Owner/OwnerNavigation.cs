namespace VirtualEconomyIndex.Web.Pages.Owner;

/// <summary>The owner pages in the order of their navigation, and the resource type of its words.</summary>
public sealed class OwnerNavigation
{
    public const string StatusPath = "/owner/status/";
    public const string WeeklyEmailPath = "/owner/weekly-email/";

    public static IReadOnlyList<string> Paths { get; } = [Visitors.IndexModel.PagePath, StatusPath, WeeklyEmailPath];
}
