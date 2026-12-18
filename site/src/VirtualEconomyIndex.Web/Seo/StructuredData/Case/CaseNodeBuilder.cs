using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Seo.StructuredData.Product;

namespace VirtualEconomyIndex.Web.Seo.StructuredData.Case;

public sealed partial class CaseNodeBuilder(
    IProductNodeBuilder productNodeBuilder,
    IOptions<CaseStructuredDataOptions> options,
    ILogger<CaseNodeBuilder> logger) : ICaseNodeBuilder
{
    private readonly Regex? forbiddenWordPattern = CreateForbiddenWordPattern(options.Value.ForbiddenWords);

    public IReadOnlyList<JsonObject> Build(PageMetadata metadata, string caseSlug, ProductFacts facts)
    {
        ArgumentNullException.ThrowIfNull(metadata);
        ArgumentNullException.ThrowIfNull(caseSlug);
        ArgumentNullException.ThrowIfNull(facts);

        var current = options.Value;
        var allowed = metadata.IndexState == IndexState.Indexable
            && current.Mode switch
            {
                CaseProductMode.All => true,
                CaseProductMode.TestBatch => current.TestBatchSlugs.Contains(caseSlug, StringComparer.Ordinal),
                _ => false,
            };

        if (!allowed)
        {
            return productNodeBuilder.BuildForItemPage(metadata, facts.Description);
        }

        var forbiddenWord = FindForbiddenWord(facts);
        if (forbiddenWord is not null)
        {
            LogForbiddenWord(logger, caseSlug, forbiddenWord);
            return productNodeBuilder.BuildForItemPage(metadata, facts.Description);
        }

        return productNodeBuilder.BuildProductNodes(metadata, facts);
    }

    private string? FindForbiddenWord(ProductFacts facts)
    {
        if (forbiddenWordPattern is null)
        {
            return null;
        }

        var match = forbiddenWordPattern.Match(facts.Description);
        if (match.Success)
        {
            return match.Value;
        }

        foreach (var property in facts.Properties)
        {
            match = forbiddenWordPattern.Match(property.Value);
            if (match.Success)
            {
                return match.Value;
            }
        }

        return null;
    }

    private static Regex? CreateForbiddenWordPattern(IList<string> forbiddenWords)
    {
        var alternatives = forbiddenWords
            .Where(word => !string.IsNullOrWhiteSpace(word))
            .Select(word => Regex.Escape(word.Trim()))
            .ToList();
        if (alternatives.Count == 0)
        {
            return null;
        }

        return new Regex(
            $@"\b(?:{string.Join('|', alternatives)})\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
            TimeSpan.FromSeconds(1));
    }

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Case {CaseSlug} would emit Product markup containing the forbidden word {ForbiddenWord}; only the WebPage node is emitted.")]
    private static partial void LogForbiddenWord(ILogger logger, string caseSlug, string forbiddenWord);
}
