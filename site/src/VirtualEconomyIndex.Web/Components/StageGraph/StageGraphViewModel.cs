namespace VirtualEconomyIndex.Web.Components.StageGraph;

/// <summary>The data the stage graph view prints.</summary>
public sealed record StageGraphViewModel(
    string LinePoints,
    string GroundPoints,
    string ViewBox,
    string StartTop,
    string DotTop,
    string FirstDay,
    string Values,
    string Prefix,
    string Suffix,
    int Decimals,
    bool IsCopper,
    IReadOnlyList<StageGraphMark> Marks,
    bool IsByHour);

/// <summary>The price at the highest or the lowest point of the line, with the place of the point in percent. <c>Side</c> says where the text stands from the point: start, middle or end, so that it stays on the screen.</summary>
public sealed record StageGraphMark(string Text, string Left, string Top, string Side, bool IsHighest);
