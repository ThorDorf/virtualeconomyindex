#pragma warning disable CA1716 // The folder name "Shared" is fixed by task FND-020.
namespace VirtualEconomyIndex.EndToEnd.Shared;

/// <summary>Untagged, so a filtered run (<c>Category!=EndToEnd</c>) finds a test here and starts no browser.</summary>
public sealed class ProjectLoadsTests
{
    [Fact]
    public void Test_project_loads_without_starting_a_browser()
    {
        Assert.NotNull(typeof(SiteCollection).GetCustomAttributes(typeof(CollectionDefinitionAttribute), false).Single());
    }
}
