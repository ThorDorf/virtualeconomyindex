namespace VirtualEconomyIndex.Web.Pages.PriceHistory;

/// <summary>A stretch of time to look back over. The slug is the query value and, with <c>Period.</c> before it, the key of the name.</summary>
/// <param name="Slug">The query value; empty for all the years, which the address does not name.</param>
/// <param name="Weeks">Its length and one more, because the current week has only begun; null for all of it.</param>
public sealed record PriceHistoryPeriod(string Slug, int? Weeks)
{
    public const string QueryName = "period";

    public static IReadOnlyList<PriceHistoryPeriod> All { get; } =
    [
        new("month", 5),
        new("year", 53),
        new("five-years", 261),
        new(string.Empty, null),
    ];

    public static PriceHistoryPeriod Of(string? slug) => All.FirstOrDefault(period => period.Slug == slug) ?? All[^1];

    public string NameKey => "Period." + (Slug.Length == 0 ? "all" : Slug);

    /// <summary>The week it starts in for something that begins with <paramref name="firstWeek"/>; null when it reaches further back.</summary>
    public int? FirstWeek(int firstWeek, int lastWeek) => Weeks is not { } weeks ? firstWeek : lastWeek - weeks >= firstWeek ? lastWeek - weeks : null;
}
