namespace VirtualEconomyIndex.Worker.Jobs.GameUpdateMonitorJob;

/// <summary>The newest hourly value of a live index against its value one window earlier.</summary>
public sealed record IndexMove(short GameIdentifier, string IndexSlug, string IndexName, decimal ValueBefore, decimal Value)
{
    public decimal ChangePercent => (Value - ValueBefore) / ValueBefore * 100m;
}
