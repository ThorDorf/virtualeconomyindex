namespace VirtualEconomyIndex.Web.Components.Skeleton;

/// <summary>The data the skeleton view prints: how many blocks of which shape. <see cref="ShapeClass"/> is the modifier suffix.</summary>
public sealed record SkeletonViewModel(SkeletonShape Shape, int Count)
{
    /// <summary>The modifier suffix of the block class, for example <c>row</c> for <c>skeleton--row</c>.</summary>
    public string ShapeClass => Shape.ToString().ToLowerInvariant();
}
