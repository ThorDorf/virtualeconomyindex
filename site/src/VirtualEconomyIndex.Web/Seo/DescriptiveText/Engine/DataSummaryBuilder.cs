using Microsoft.Extensions.Localization;

namespace VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;

/// <summary>The data summary builder for one facts type; registered as an open generic.</summary>
/// <typeparam name="TFacts">The facts of one page type.</typeparam>
public sealed class DataSummaryBuilder<TFacts> : IDataSummaryBuilder<TFacts>
{
    /// <summary>The fewest phrasings a family may have (playbook section 3.4).</summary>
    public const int MinimumPhrasingCount = 4;

    private readonly IReadOnlyList<ISentenceFamily<TFacts>> families;
    private readonly IStringLocalizerFactory localizerFactory;

    public DataSummaryBuilder(IEnumerable<ISentenceFamily<TFacts>> families, IStringLocalizerFactory localizerFactory)
    {
        ArgumentNullException.ThrowIfNull(families);
        this.localizerFactory = localizerFactory ?? throw new ArgumentNullException(nameof(localizerFactory));
        this.families = families
            .OrderBy(family => family.Order)
            .ThenBy(family => family.Key, StringComparer.Ordinal)
            .ToList();
    }

    public DataSummary Build(long pageIdentifier, TFacts facts, int minimumSentences, int maximumSentences)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(minimumSentences);
        ArgumentOutOfRangeException.ThrowIfLessThan(maximumSentences, minimumSentences);

        var sentences = new List<string>();
        foreach (var family in families)
        {
            var phrasings = ReadPhrasings(family);
            if (sentences.Count >= maximumSentences || !family.Applies(facts))
            {
                continue;
            }

            var index = StablePhrasingSelector.Select(family.Key, pageIdentifier, phrasings.Count);
            var sentence = SentenceRenderer.Render(phrasings[index], family.GetValues(facts));
            if (sentence is not null)
            {
                sentences.Add(sentence);
            }
        }

        return new DataSummary(sentences, sentences.Count >= minimumSentences);
    }

    /// <summary>Reads every phrasing, so a family with too few phrasings or a missing resource fails on any page.</summary>
    private List<string> ReadPhrasings(ISentenceFamily<TFacts> family)
    {
        var keys = family.PhrasingResourceKeys;
        if (keys is null || keys.Count < MinimumPhrasingCount)
        {
            throw new InvalidOperationException(
                $"The sentence family '{family.Key}' has {keys?.Count ?? 0} phrasings; at least {MinimumPhrasingCount} are required.");
        }

        var localizer = localizerFactory.Create(family.ResourceType);
        var phrasings = new List<string>(keys.Count);
        foreach (var key in keys)
        {
            var phrasing = localizer[key];
            if (phrasing.ResourceNotFound || string.IsNullOrWhiteSpace(phrasing.Value))
            {
                throw new InvalidOperationException(
                    $"The sentence family '{family.Key}' has no resource '{key}' in the resource file of {family.ResourceType.FullName}.");
            }

            phrasings.Add(phrasing.Value);
        }

        return phrasings;
    }
}
