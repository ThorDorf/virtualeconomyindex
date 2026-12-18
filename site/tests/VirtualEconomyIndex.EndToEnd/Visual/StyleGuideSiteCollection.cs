namespace VirtualEconomyIndex.EndToEnd.Visual;

/// <summary>Style guide tests join this collection, so one application with the style guide switched on and one browser serve them all.</summary>
#pragma warning disable CA1711 // The class name is fixed by task DES-011.
[CollectionDefinition(Name)]
public sealed class StyleGuideSiteCollection : ICollectionFixture<StyleGuideSiteFixture>
{
    public const string Name = "StyleGuideSite";
}
