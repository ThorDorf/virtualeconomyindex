namespace VirtualEconomyIndex.Data.Seeding;

/// <summary>The identifier, slug and name of a collection or an index, read without its <c>DATE</c> columns (see <see cref="SiteSampleItem"/>).</summary>
internal sealed record SiteSampleEntity(int Identifier, string Slug, string Name);
