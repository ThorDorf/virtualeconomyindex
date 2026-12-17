using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Components.Navigation;

namespace VirtualEconomyIndex.Web.Tests.Components.Navigation;

public sealed class NavigationLabelTests
{
    private sealed class FakeLocalizerFactory : IStringLocalizerFactory
    {
        public Type? RequestedType { get; private set; }

        public IStringLocalizer Create(Type resourceSource)
        {
            RequestedType = resourceSource;
            return new FakeLocalizer();
        }

        public IStringLocalizer Create(string baseName, string location) => new FakeLocalizer();
    }

    private sealed class FakeLocalizer : IStringLocalizer
    {
        public LocalizedString this[string name] => new(name, "Label of " + name);

        public LocalizedString this[string name, params object[] arguments] => this[name];

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }

    [Fact]
    public void The_label_comes_from_the_resource_type_and_key_of_the_entry()
    {
        var factory = new FakeLocalizerFactory();
        var entry = new NavigationEntry(NavigationArea.Header, "Prices", typeof(NavigationLabelTests), "/prices/", 1, null);

        Assert.Equal("Label of Prices", NavigationLabel.Resolve(entry, factory));
        Assert.Equal(typeof(NavigationLabelTests), factory.RequestedType);
    }
}
