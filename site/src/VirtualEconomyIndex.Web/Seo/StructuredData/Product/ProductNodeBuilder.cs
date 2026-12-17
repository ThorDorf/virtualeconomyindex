using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Seo.StructuredData.Product;

public sealed class ProductNodeBuilder(
    IWebPageNodeBuilder webPageNodeBuilder,
    StructuredDataIdentifiers identifiers,
    IAbsoluteUrlBuilder absoluteUrlBuilder,
    IOptions<ProductMarkupOptions> options) : IProductNodeBuilder
{
    private const string CategorySeparator = " > ";
    private const string Currency = "USD";

    public IReadOnlyList<JsonObject> BuildForItemPage(PageMetadata metadata, string description)
    {
        ArgumentNullException.ThrowIfNull(metadata);
        ArgumentNullException.ThrowIfNull(description);
        return [webPageNodeBuilder.Build(metadata, description: description)];
    }

    public IReadOnlyList<JsonObject> BuildProductNodes(PageMetadata metadata, ProductFacts facts)
    {
        ArgumentNullException.ThrowIfNull(metadata);
        ArgumentNullException.ThrowIfNull(facts);

        if (facts.LowestPrice is not { } lowestPrice || facts.OfferCount < 1)
        {
            return [webPageNodeBuilder.Build(metadata)];
        }

        var productIdentifier = identifiers.ForFragment(facts.Path, "product");
        var product = new JsonObject
        {
            ["@type"] = "Product",
            ["@id"] = productIdentifier,
            ["name"] = facts.Name,
            ["description"] = facts.Description,
            ["image"] = absoluteUrlBuilder.Build(facts.ImagePath),
            ["url"] = identifiers.ForPage(facts.Path),
            ["category"] = string.Join(CategorySeparator, facts.CategoryTrail),
        };

        if (facts.Properties.Count > 0)
        {
            var properties = new JsonArray();
            foreach (var property in facts.Properties)
            {
                properties.Add(new JsonObject
                {
                    ["@type"] = "PropertyValue",
                    ["name"] = property.Key,
                    ["value"] = property.Value,
                });
            }

            product["additionalProperty"] = properties;
        }

        product["offers"] = new JsonObject
        {
            ["@type"] = "AggregateOffer",
            ["priceCurrency"] = Currency,
            ["lowPrice"] = JsonLdFormats.Money(lowestPrice),
            ["highPrice"] = JsonLdFormats.Money(facts.HighestPrice ?? lowestPrice),
            ["offerCount"] = facts.OfferCount,
        };

        return [webPageNodeBuilder.Build(metadata, mainEntityIdentifier: productIdentifier), product];
    }

    public IReadOnlyList<JsonObject> BuildForVariantPage(PageMetadata metadata, ProductFacts facts)
    {
        ArgumentNullException.ThrowIfNull(metadata);
        ArgumentNullException.ThrowIfNull(facts);

        var current = options.Value;
        var allowed = metadata.IndexState == IndexState.Indexable
            && current.Mode switch
            {
                ProductMarkupMode.All => true,
                ProductMarkupMode.TestBatch => current.TestBatchPaths.Contains(facts.Path, StringComparer.Ordinal),
                _ => false,
            };

        return allowed ? BuildProductNodes(metadata, facts) : [webPageNodeBuilder.Build(metadata)];
    }
}
