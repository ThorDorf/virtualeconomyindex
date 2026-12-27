using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Features.Analytics;

/// <summary>The <c>Analytics:Visitors</c> section: what tells a program from a person, and the names of the sources.</summary>
public sealed class VisitorOptions
{
    public const string SectionName = "Analytics:Visitors";

    /// <summary>A browser name or brand that holds one of these is a program.</summary>
    public List<string> ProgramTokens { get; set; } = [];

    /// <summary>The source of a visit whose request names no page it came from.</summary>
    [Required(AllowEmptyStrings = false)]
    public string NoAddressSource { get; set; } = string.Empty;

    /// <summary>The source of a visit that a link of another site started, when that site does not say which it is.</summary>
    [Required(AllowEmptyStrings = false)]
    public string HiddenAddressSource { get; set; } = string.Empty;

    /// <summary>The first whole day without programs and our own visits in the numbers. Earlier days are too high to compare with.</summary>
    public DateOnly ComparableFrom { get; set; }

    /// <summary>The days in the graph of <c>/owner/visitors/</c>.</summary>
    [Range(7, 60)]
    public int GraphDays { get; set; }

    [Required]
    [ValidateObjectMembers]
    public PageListReadingOptions PageListReading { get; set; } = new();

    /// <summary>The parameters with which our own links lead to another address of the same page.</summary>
    public List<string> ChoiceParameters { get; set; } = [];

    public List<VisitSourceOptions> Sources { get; set; } = [];
}
