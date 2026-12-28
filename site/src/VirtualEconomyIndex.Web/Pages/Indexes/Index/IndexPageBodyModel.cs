using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Components.ItemGrid;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Indexes.Index;

/// <summary>The opening of an index page: the pictures of what it holds, its level, its change and its line.</summary>
/// <param name="Title">What the index is about in the words of a player.</param>
/// <param name="Name">The official name of the index, by which it is quoted.</param>
/// <param name="Game">The game.</param>
/// <param name="Lead">One sentence on what it holds.</param>
/// <param name="Trail">The breadcrumb.</param>
/// <param name="Pictures">The items it holds, the heaviest first; each is a link.</param>
/// <param name="Level">The value, such as "3.93B gp" or "1,000.86 points"; null before the first value.</param>
/// <param name="IsLevelFirst">True when the level is an amount of money and stands large; points mean little by themselves, so the change does.</param>
/// <param name="Change">The change over the line; null without a line.</param>
/// <param name="ChangeIcon">Its arrow.</param>
/// <param name="ChangeWindow">The days it covers.</param>
/// <param name="UpdatedAt">When the value was calculated.</param>
/// <param name="Points">The line, in the unit of the level.</param>
/// <param name="PointFormat">How the script prints a value of the line.</param>
/// <param name="Choices">The ranges of the line.</param>
public sealed record IndexStage(
    string Title,
    string Name,
    string? Game,
    string Lead,
    IReadOnlyList<BreadcrumbItem> Trail,
    IReadOnlyList<ItemGridEntry> Pictures,
    string? Level,
    bool IsLevelFirst,
    string? Change,
    string? ChangeIcon,
    string? ChangeWindow,
    DateTimeOffset? UpdatedAt,
    IReadOnlyList<ChartPoint> Points,
    StageNumberFormat PointFormat,
    IReadOnlyList<ChoiceItem> Choices)
{
    /// <summary>At the top of the start page of a game: that game. Null on the page of the index itself.</summary>
    public IndexStageHost? Host { get; init; }
}

/// <summary>The start page of a game on which a set stands.</summary>
/// <param name="Heading">The heading of that page.</param>
/// <param name="Detail">What the page has, such as "4,682 items", or null.</param>
/// <param name="SetPath">The page of the set.</param>
public sealed record IndexStageHost(string Heading, string? Detail, string SetPath);

/// <summary>Everything the view of the index page prints, already formatted.</summary>
/// <param name="Name">The name of the index.</param>
/// <param name="Stage">The opening of the page.</param>
/// <param name="CloseText">The sentence with the last daily close and its date, or null before the first close.</param>
/// <param name="Unit">Points, or dollars for the market capitalisation index.</param>
/// <param name="Chart">The series of the chart.</param>
/// <param name="MethodologyPath">The methodology page of the index.</param>
/// <param name="Tiles">The past year in numbers.</param>
/// <param name="CardsHeading">The heading of <paramref name="Cards"/>.</param>
/// <param name="Cards">What the index holds: all of it, or the items that moved it most.</param>
/// <param name="Constituents">The table of every item when the cards do not show them all; otherwise null.</param>
/// <param name="MethodologySummary">How the index is calculated, in a few sentences.</param>
/// <param name="CitationText">The text to quote, or null before the first close.</param>
/// <param name="DownloadUrl">The CSV of the daily closes, or null while the data interface is switched off.</param>
/// <param name="OtherIndexes">The other live indexes.</param>
/// <param name="Sections">The hosted sections.</param>
public sealed record IndexPageBodyModel(
    string Name,
    IndexStage Stage,
    string? CloseText,
    ChartUnit Unit,
    IndexChartData Chart,
    string MethodologyPath,
    IReadOnlyList<IndexPageTile> Tiles,
    string CardsHeading,
    IReadOnlyList<ItemGridEntry> Cards,
    IndexPageConstituentsModel? Constituents,
    string MethodologySummary,
    string? CitationText,
    string? DownloadUrl,
    IReadOnlyList<GearSet> OtherIndexes,
    IReadOnlyList<RenderedPageSection> Sections);
