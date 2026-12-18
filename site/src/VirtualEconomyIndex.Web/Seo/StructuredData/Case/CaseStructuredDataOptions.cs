using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Seo.StructuredData.Case;

/// <summary>The <c>StructuredData:CaseProduct</c> section, with its defaults in <c>Configuration/Web.SeoCaseStructuredData.json</c>.</summary>
public sealed class CaseStructuredDataOptions
{
    public const string SectionName = "StructuredData:CaseProduct";

    [EnumDataType(typeof(CaseProductMode))]
    public CaseProductMode Mode { get; set; } = CaseProductMode.None;

    /// <summary>Case slugs of the test batch; ordinal comparison. Empty until SEO-035 names the batch.</summary>
    public IList<string> TestBatchSlugs { get; set; } = [];

    /// <summary>Words and phrases that must not appear in the description or the property values of a case <c>Product</c> node (whole word, case-insensitive).</summary>
    [MinLength(1)]
    public IList<string> ForbiddenWords { get; set; } = [];
}
