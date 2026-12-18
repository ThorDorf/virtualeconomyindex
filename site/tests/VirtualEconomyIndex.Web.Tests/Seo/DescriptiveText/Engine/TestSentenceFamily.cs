using VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;

namespace VirtualEconomyIndex.Web.Tests.Seo.DescriptiveText.Engine;

/// <summary>A sentence family for the engine tests whose phrasings live in a <see cref="FakeStringLocalizerFactory"/>.</summary>
public sealed class TestSentenceFamily : ISentenceFamily<TestSummaryFacts>
{
    public TestSentenceFamily(string key, int order, params string[] phrasingResourceKeys)
    {
        Key = key;
        Order = order;
        PhrasingResourceKeys = phrasingResourceKeys.Length == 0
            ? ["Phrasing1", "Phrasing2", "Phrasing3", "Phrasing4"]
            : phrasingResourceKeys;
    }

    public string Key { get; }

    public int Order { get; }

    public Type ResourceType => typeof(TestSentenceFamily);

    public IReadOnlyList<string> PhrasingResourceKeys { get; }

    public bool Applies(TestSummaryFacts facts) => facts.Applies;

    public IReadOnlyDictionary<string, string> GetValues(TestSummaryFacts facts)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal) { ["family"] = Key };
        if (facts.Price is not null)
        {
            values["price"] = facts.Price;
        }

        if (facts.Count is not null)
        {
            values["count"] = facts.Count;
        }

        return values;
    }
}
