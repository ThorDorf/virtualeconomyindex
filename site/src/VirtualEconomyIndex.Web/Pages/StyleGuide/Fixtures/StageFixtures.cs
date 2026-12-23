using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.Stage;

namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>Sample data for the Stage examples.</summary>
public static class StageFixtures
{
    private static readonly IReadOnlyList<ChartPoint> Points = SparklineFixtures.Gain
        .Select((close, day) => new ChartPoint(new DateOnly(2026, 11, 1).AddDays(day), close))
        .ToList();

    public static StageContent Picture { get; } = new(
        "Redline", "AK-47", ImageKey: ItemImageFixtures.ImageKey, Tint: 1, Number: "$31.65", ChangePercent: 0.8m, ChangeWindow: "in 24 hours",
        Note: "Typical price, Field-Tested", Points: Points, PointFormat: StageNumberFormat.Dollars,
        Choices: [new("1W", "#", false), new("1M", "#", false), new("3M", "#", true)], ActionText: "See every offer", ActionUrl: "#");

    public static StageContent WithoutPicture { get; } = new(
        "VEI CS2 100", "Index", "The hundred most traded Counter-Strike 2 items in one number.", Tint: 7, Number: "1,042.37",
        ChangePercent: -1.6m, ChangeWindow: "this month", Note: "Daily close", Points: Points, PointFormat: new StageNumberFormat("", 2));

    public static StageContent Unit { get; } = new("Abyssal whip", "Old School RuneScape", Tint: 3, Number: "8,194,000,000", Unit: "gold", Points: Points, PointFormat: new StageNumberFormat());

    public static StageContent NameOnly { get; } = new("Nothing but a name", Tint: 5);

    /// <summary>The opening of a page: the breadcrumb stands on the stage.</summary>
    public static StageContent Trail { get; } = WithoutPicture with { Trail = [new("Home", "/"), new("Indexes", "#"), new("CS2 100", null)] };

    public static StageContent PairLeft { get; } = Picture with { Choices = null, ActionText = "Higher", Points = null };

    public static StageContent PairRight { get; } = PairLeft with { Name = "Asiimov", Kind = "AWP", Tint = 7, Number = null, ChangePercent = null, Note = null, ActionText = "Lower" };
}
