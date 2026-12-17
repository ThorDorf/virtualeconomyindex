namespace VirtualEconomyIndex.Web.Seo.StructuredData.Product;

/// <summary>Which released variant pages emit a <c>Product</c> node.</summary>
public enum ProductMarkupMode
{
    /// <summary>No variant page emits <c>Product</c>.</summary>
    None,

    /// <summary>Only the variant pages listed in <see cref="ProductMarkupOptions.TestBatchPaths"/>.</summary>
    TestBatch,

    /// <summary>Every indexable variant page.</summary>
    All,
}
