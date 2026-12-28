using VirtualEconomyIndex.Web.Components.Stage;

namespace VirtualEconomyIndex.Web.Components.StageGraph;

/// <summary>The data the stage graph view prints.</summary>
public sealed record StageGraphViewModel(
    string LinePoints,
    string GroundPoints,
    string ViewBox,
    string StartTop,
    string DotTop,
    string Direction,
    string FirstDay,
    string Values,
    StageNumberFormat Format,
    IReadOnlyList<StageGraphMark> Marks,
    IReadOnlyList<StageGraphStep> PriceSteps,
    IReadOnlyList<StageGraphDate> Dates,
    bool IsByHour);

/// <summary>The price at the highest or the lowest point of the line, with the place of the point in percent. <c>Side</c> says where the text stands from the point: start, middle or end, so that it stays on the screen.</summary>
public sealed record StageGraphMark(string Text, string Left, string Top, string Side, bool IsHighest);

/// <summary>A round price beside the graph, with its height in percent.</summary>
public sealed record StageGraphStep(string Top, string Text);

/// <summary>A date below the graph, with its place in percent. <c>Side</c> says where the text stands from the point: start, middle or end.</summary>
public sealed record StageGraphDate(string Left, string Side, string Text);
