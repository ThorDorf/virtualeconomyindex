using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.Board;

/// <summary>The most traded items of a game as an exchange board.</summary>
/// <param name="Heading">What the whole exchange trades per day.</param>
/// <param name="Note">How that figure is counted.</param>
/// <param name="ChangeWindowLabel">The heading of the long price change.</param>
/// <param name="DailyValueLabel">The heading of the value traded, in the money of the game.</param>
/// <param name="Rows">The items, the most value traded first.</param>
/// <param name="Link">The way to the whole list, or null on its own page.</param>
/// <param name="Tint">The colour of the game: a hue step of the design system.</param>
public sealed record ExchangeBoardContent(
    string Heading,
    string Note,
    string ChangeWindowLabel,
    string DailyValueLabel,
    IReadOnlyList<ExchangeBoardRow> Rows,
    ChoiceItem? Link,
    int Tint) : IPageOpening
{
    /// <summary>The name of the page, when the board opens it.</summary>
    public string? PageName { get; init; }

    /// <summary>The way to the page, when the board opens it.</summary>
    public IReadOnlyList<BreadcrumbItem> Trail { get; init; } = [];

    /// <summary>The day of the newest prices; printed when the board opens the page.</summary>
    public DateTime? UpdatedAtUtc { get; init; }

    public IPageOpening OpenPage(string pageName, IReadOnlyList<BreadcrumbItem> trail) => this with { PageName = pageName, Trail = trail };
}
