namespace VirtualEconomyIndex.Web.Components.RarityBadge;

/// <summary>The values the RarityBadge markup is written from; every value is resolved by <see cref="RarityBadgeViewComponent"/>.</summary>
/// <param name="GradeLabel">The localised grade label.</param>
/// <param name="GradeColourToken">The colour token name of the grade.</param>
/// <param name="QualityLabel">The localised quality label, or <c>null</c> for a normal item.</param>
/// <param name="QualityColourToken">The colour token name of the quality, or <c>null</c> for a normal item.</param>
public sealed record RarityBadgeViewModel(
    string GradeLabel,
    string GradeColourToken,
    string? QualityLabel,
    string? QualityColourToken);
