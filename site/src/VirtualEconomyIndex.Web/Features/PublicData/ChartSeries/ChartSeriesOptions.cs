using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Features.PublicData.ChartSeries;

/// <summary>The <c>PublicData:ChartSeries</c> configuration section, with its defaults in <c>Configuration/Web.ChartSeriesEndpoint.json</c>.</summary>
public sealed class ChartSeriesOptions
{
    public const string SectionName = "PublicData:ChartSeries";

    /// <summary>The longest history a response that leaves our own pages holds, in days (MON-1); the graphs on them go back <c>ItemPriceHistory:MaximumDays</c>.</summary>
    [Range(1, 3650)]
    public int MaximumDays { get; set; }
}
