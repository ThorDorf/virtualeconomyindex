using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Features.PublicData.ChartSeries;

/// <summary>The <c>PublicData:ChartSeries</c> configuration section, with its defaults in <c>Configuration/Web.ChartSeriesEndpoint.json</c>.</summary>
public sealed class ChartSeriesOptions
{
    public const string SectionName = "PublicData:ChartSeries";

    /// <summary>The longest history a public response holds, in days; equal to <c>Plans:Free:HistoryDays</c> (MON-1).</summary>
    [Range(1, 3650)]
    public int MaximumDays { get; set; }
}
