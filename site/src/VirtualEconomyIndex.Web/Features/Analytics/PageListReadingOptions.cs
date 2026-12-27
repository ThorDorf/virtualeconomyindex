using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Features.Analytics;

/// <summary>From when on <see cref="PageListReading"/> takes the visits without a source on a day for those of a program.</summary>
public sealed class PageListReadingOptions
{
    /// <summary>
    /// The first whole day on which the addresses of a page were counted apart (<see cref="PageChoiceReader"/>). On earlier days a program
    /// that opened hundreds of addresses of a calculator stands in the counts as hundreds of visits to one page.
    /// </summary>
    public DateOnly ChoicesCountedFrom { get; set; }

    /// <summary>So many different addresses were opened without a source.</summary>
    [Range(1, int.MaxValue)]
    public int MinimumPages { get; set; }

    /// <summary>An address opened more often without a source keeps its visits: many people may have followed one link.</summary>
    [Range(1, int.MaxValue)]
    public int MaximumVisitsPerPage { get; set; }
}
