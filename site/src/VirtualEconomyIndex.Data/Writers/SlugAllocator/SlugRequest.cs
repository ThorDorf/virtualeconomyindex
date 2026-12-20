namespace VirtualEconomyIndex.Data.Writers;

/// <summary>One entity whose slug <see cref="ISlugAllocator.AllocateManyAsync"/> allocates.</summary>
/// <param name="DisplayName">The name the slug is generated from.</param>
/// <param name="EntityIdentifier">The identifier of the entity's row.</param>
public sealed record SlugRequest(string DisplayName, int EntityIdentifier);
