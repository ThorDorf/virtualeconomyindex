namespace VirtualEconomyIndex.Web.Components.Sparkline;

/// <summary>The data the sparkline view prints. <paramref name="Modifier"/> is <c>gain</c>, <c>loss</c>, <c>neutral</c> or <c>empty</c>.</summary>
public sealed record SparklineViewModel(
    string Modifier,
    bool IsEmpty,
    string PolylinePoints,
    int Width,
    int Height,
    int DashStart,
    int DashEnd,
    int DashY);
