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
    bool IsCopper);
