namespace VirtualEconomyIndex.Web.Components.StageGraph;

/// <summary>The data the stage graph view prints.</summary>
public sealed record StageGraphViewModel(
    string LinePoints,
    string GroundPoints,
    string ViewBox,
    string DotLeft,
    string DotTop,
    string FirstDay,
    string Values);
