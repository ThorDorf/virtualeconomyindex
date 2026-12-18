using System.Text.Json.Nodes;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Seo.StructuredData.Dataset;

public sealed class DatasetNodeBuilder(
    IWebPageNodeBuilder webPageNodeBuilder,
    StructuredDataIdentifiers identifiers,
    IAbsoluteUrlBuilder absoluteUrlBuilder) : IDatasetNodeBuilder
{
    private const string TermsPath = "/legal/terms/";
    private const string DownloadEncodingFormat = "text/csv";

    public IReadOnlyList<JsonObject> Build(PageMetadata metadata, DatasetFacts facts)
    {
        ArgumentNullException.ThrowIfNull(metadata);
        ArgumentNullException.ThrowIfNull(facts);

        var datasetIdentifier = identifiers.ForFragment(facts.Path, "dataset");
        var dataset = new JsonObject
        {
            ["@type"] = "Dataset",
            ["@id"] = datasetIdentifier,
            ["name"] = facts.Name,
            ["description"] = facts.Description,
            ["url"] = identifiers.ForPage(facts.Path),
            ["creator"] = new JsonObject { ["@id"] = identifiers.Organization },
            ["license"] = absoluteUrlBuilder.Build(TermsPath),
            ["isAccessibleForFree"] = true,
            ["temporalCoverage"] = JsonLdFormats.Date(facts.FirstDate) + "/..",
        };

        if (metadata.ContentModifiedAtUtc is { } modifiedAtUtc)
        {
            dataset["dateModified"] = JsonLdFormats.Instant(modifiedAtUtc);
        }

        dataset["variableMeasured"] = facts.VariableMeasured;

        if (facts.MethodologyPath is not null)
        {
            dataset["measurementTechnique"] = absoluteUrlBuilder.Build(facts.MethodologyPath);
        }

        if (facts.DownloadUrl is not null)
        {
            dataset["distribution"] = new JsonObject
            {
                ["@type"] = "DataDownload",
                ["encodingFormat"] = DownloadEncodingFormat,
                ["contentUrl"] = facts.DownloadUrl,
            };
        }

        return [webPageNodeBuilder.Build(metadata, mainEntityIdentifier: datasetIdentifier), dataset];
    }
}
