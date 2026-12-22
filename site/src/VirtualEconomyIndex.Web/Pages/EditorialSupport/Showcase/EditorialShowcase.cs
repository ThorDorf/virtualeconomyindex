using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.Stage;

namespace VirtualEconomyIndex.Web.Pages.EditorialSupport.Showcase;

/// <summary>What stands on the stage of an editorial page: the item it is about, or the line of its own first chart.</summary>
/// <param name="ImageKey">The picture address of the item, or null for a chart that is not about an item.</param>
/// <param name="Tint">The background colour.</param>
/// <param name="Points">The line, oldest first; may be empty.</param>
/// <param name="PointFormat">How a value of the line is printed.</param>
/// <param name="Number">The latest value as printed, or null when there is none.</param>
/// <param name="ChangePercent">The change over <paramref name="Points"/>, or null without a line.</param>
/// <param name="ChangeWindow">The words after the change, such as "in 90 days".</param>
/// <param name="Subject">What the number is, such as "Typical price of AK-47 | Redline, Field-Tested".</param>
/// <param name="UpdatedAt">When the price was calculated, or null for a chart, whose values are daily closes.</param>
/// <param name="ActionText">The text of the button, or null without a page to go to.</param>
/// <param name="ActionUrl">Where the button leads.</param>
public sealed record EditorialShowcase(
    string? ImageKey,
    int? Tint,
    IReadOnlyList<ChartPoint> Points,
    StageNumberFormat PointFormat,
    string? Number,
    decimal? ChangePercent,
    string? ChangeWindow,
    string? Subject,
    DateTimeOffset? UpdatedAt,
    string? ActionText,
    string? ActionUrl)
{
    /// <summary>The colour of a page that shows no item: one blue for everything there is to read.</summary>
    public const int ReadingTint = 7;

    /// <summary>A page that shows neither an item nor a chart.</summary>
    public static EditorialShowcase Empty { get; } = new(null, ReadingTint, [], StageNumberFormat.Dollars, null, null, null, null, null, null, null);

    /// <summary>The stage with this showcase under the heading of a page.</summary>
    public StageContent ToStage(string heading, string? lead, IReadOnlyList<BreadcrumbItem> trail) => new(
        heading,
        Lead: lead,
        ImageKey: ImageKey,
        Tint: Tint,
        Number: Number,
        ChangePercent: ChangePercent,
        ChangeWindow: ChangeWindow,
        Note: Subject,
        UpdatedAt: UpdatedAt,
        Points: Points,
        PointFormat: PointFormat,
        ActionText: ActionText,
        ActionUrl: ActionUrl,
        Trail: trail);
}
