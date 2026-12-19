using VirtualEconomyIndex.Web.Components.Formatting;

namespace VirtualEconomyIndex.Web.Components.SparklineRendering;

/// <summary>The drawn form of a sparkline (design document section 6.2).</summary>
/// <param name="PolylinePoints">The value of the polyline <c>points</c> attribute; empty when <paramref name="IsEmpty"/> is true.</param>
/// <param name="Direction">Direction between first and last point, decided after rounding the change to one decimal.</param>
/// <param name="IsEmpty">True when the series has fewer than two points.</param>
/// <param name="Width">The width in units.</param>
/// <param name="Height">The height in units.</param>
public sealed record SparklineRendering(string PolylinePoints, ChangeDirection Direction, bool IsEmpty, int Width, int Height);
