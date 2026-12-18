using VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;

namespace VirtualEconomyIndex.Web.Tests.Seo.DescriptiveText.Engine;

/// <summary>Measures how evenly a sentence family's phrasings spread over pages (playbook section 3.4: at most 40 percent).</summary>
public static class PhrasingDistribution
{
    /// <summary>The largest share of <paramref name="pageIdentifiers"/> that one phrasing of <paramref name="family"/> receives.</summary>
    public static double MaximumShare<TFacts>(ISentenceFamily<TFacts> family, IEnumerable<long> pageIdentifiers)
    {
        ArgumentNullException.ThrowIfNull(family);
        ArgumentNullException.ThrowIfNull(pageIdentifiers);

        var phrasingCount = family.PhrasingResourceKeys.Count;
        var counts = new int[phrasingCount];
        var total = 0;
        foreach (var pageIdentifier in pageIdentifiers)
        {
            counts[StablePhrasingSelector.Select(family.Key, pageIdentifier, phrasingCount)]++;
            total++;
        }

        if (total == 0)
        {
            throw new ArgumentException("At least one page identifier is required.", nameof(pageIdentifiers));
        }

        return (double)counts.Max() / total;
    }
}
