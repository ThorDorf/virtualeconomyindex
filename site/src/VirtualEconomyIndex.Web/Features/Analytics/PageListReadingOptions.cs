using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Features.Analytics;

/// <summary>From when on <see cref="PageListReading"/> takes the visits without a source on a day for those of a program.</summary>
public sealed class PageListReadingOptions
{
    /// <summary>So many different pages were opened without a source.</summary>
    [Range(1, int.MaxValue)]
    public int MinimumPages { get; set; }

    /// <summary>A page opened more often without a source keeps its visits: many people may have followed one link.</summary>
    [Range(1, int.MaxValue)]
    public int MaximumVisitsPerPage { get; set; }
}
