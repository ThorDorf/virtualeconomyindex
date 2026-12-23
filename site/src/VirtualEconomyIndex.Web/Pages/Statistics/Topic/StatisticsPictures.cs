using VirtualEconomyIndex.Web.Components.ItemGrid;
using VirtualEconomyIndex.Web.Components.ShareBars;

namespace VirtualEconomyIndex.Web.Pages.Statistics.Topic;

/// <summary>What a statistics page shows before it says anything.</summary>
/// <param name="BarsLabel">What the bars compare.</param>
/// <param name="Bars">The bars below the stage; empty without figures.</param>
/// <param name="BarsNote">What the bars leave out, or null.</param>
/// <param name="Rows">The rows of item cards, without the empty ones.</param>
public sealed record StatisticsPictures(string BarsLabel, IReadOnlyList<ShareBar> Bars, string? BarsNote, IReadOnlyList<StatisticsCardRow> Rows);

/// <summary>A heading and the item cards below it.</summary>
/// <param name="Heading">What the items have in common.</param>
/// <param name="Url">Where the whole list is, or null when the row shows it all.</param>
/// <param name="Items">The items.</param>
public sealed record StatisticsCardRow(string Heading, string? Url, IReadOnlyList<ItemGridEntry> Items);
