#pragma warning disable CA1716 // The folder name "Shared" is fixed by task FND-020.
namespace VirtualEconomyIndex.EndToEnd.Shared;

/// <summary>Every end-to-end test class joins this collection, so one application and one browser serve the whole run.</summary>
#pragma warning disable CA1711 // The class name is fixed by task FND-020.
[CollectionDefinition("Site")]
public sealed class SiteCollection : ICollectionFixture<SiteFixture>
{
}
