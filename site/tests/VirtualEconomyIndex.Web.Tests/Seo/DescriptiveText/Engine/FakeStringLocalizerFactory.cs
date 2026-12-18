using Microsoft.Extensions.Localization;

namespace VirtualEconomyIndex.Web.Tests.Seo.DescriptiveText.Engine;

/// <summary>A localizer factory that serves the same in-memory phrasings for every resource type.</summary>
public sealed class FakeStringLocalizerFactory : IStringLocalizerFactory
{
    private readonly IReadOnlyDictionary<string, string> resources;

    public FakeStringLocalizerFactory(IReadOnlyDictionary<string, string> resources)
    {
        this.resources = resources;
    }

    /// <summary>Four phrasings per family with different sentence structures and the tokens family, price and count.</summary>
    public static FakeStringLocalizerFactory WithFourPhrasings() => new(new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["Phrasing1"] = "First {family}: {price} across {count} marketplaces.",
        ["Phrasing2"] = "Second {family}: {count} marketplaces list it at {price}.",
        ["Phrasing3"] = "Third {family}: at {price}, on {count} marketplaces.",
        ["Phrasing4"] = "Fourth {family}: {count} marketplaces, {price}.",
        ["NoNumbers"] = "Fifth {family} without numbers.",
    });

    public IStringLocalizer Create(Type resourceSource) => new FakeStringLocalizer(resources);

    public IStringLocalizer Create(string baseName, string location) => new FakeStringLocalizer(resources);

    private sealed class FakeStringLocalizer(IReadOnlyDictionary<string, string> resources) : IStringLocalizer
    {
        public LocalizedString this[string name] => resources.TryGetValue(name, out var value)
            ? new LocalizedString(name, value, resourceNotFound: false)
            : new LocalizedString(name, name, resourceNotFound: true);

        public LocalizedString this[string name, params object[] arguments] => this[name];

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) =>
            resources.Select(pair => new LocalizedString(pair.Key, pair.Value, resourceNotFound: false));
    }
}
