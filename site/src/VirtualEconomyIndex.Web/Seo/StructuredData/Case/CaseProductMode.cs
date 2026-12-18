namespace VirtualEconomyIndex.Web.Seo.StructuredData.Case;

/// <summary>Which case pages emit a <c>Product</c> node.</summary>
public enum CaseProductMode
{
    /// <summary>No case page emits <c>Product</c>.</summary>
    None,

    /// <summary>Only the case pages listed in <see cref="CaseStructuredDataOptions.TestBatchSlugs"/>.</summary>
    TestBatch,

    /// <summary>Every indexable case page.</summary>
    All,
}
