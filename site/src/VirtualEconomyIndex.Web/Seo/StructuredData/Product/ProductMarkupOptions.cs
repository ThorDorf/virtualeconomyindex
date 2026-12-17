using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Seo.StructuredData.Product;

/// <summary>The <c>StructuredData:VariantProduct</c> section, with its defaults in <c>Configuration/Web.SeoProductStructuredData.json</c>.</summary>
public sealed class ProductMarkupOptions
{
    public const string SectionName = "StructuredData:VariantProduct";

    [EnumDataType(typeof(ProductMarkupMode))]
    public ProductMarkupMode Mode { get; set; } = ProductMarkupMode.TestBatch;

    /// <summary>Variant page paths of the test batch; ordinal comparison. Empty until the owner names a batch.</summary>
    public IList<string> TestBatchPaths { get; set; } = [];
}
