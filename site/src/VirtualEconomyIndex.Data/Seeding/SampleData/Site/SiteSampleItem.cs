namespace VirtualEconomyIndex.Data.Seeding;

/// <summary>The columns of an item the page planning needs; the Oracle provider cannot read the <c>DATE</c> column of <c>items</c> into <see cref="DateOnly"/>, so entities are not loaded whole.</summary>
internal sealed record SiteSampleItem(int Identifier, string Name, string Slug, string SourceKey, int? CategoryIdentifier, int? DefaultVariantIdentifier);
