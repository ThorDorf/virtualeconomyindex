namespace VirtualEconomyIndex.Web.Features.Content.FrontMatter;

/// <summary>The rules checked by <see cref="ContentFrontMatterValidator"/>, one value per rule of the front matter table.</summary>
public enum ContentValidationRule
{
    TitleLength,
    DescriptionLength,
    SlugFormat,
    TakeawayCount,
    SourceCount,
    AuthorMissing,
    ReviewerSameAsAuthor,
    PublishedFieldMissing,
    GlossaryTermMissing,
    ShortDefinitionTooLong,
    MarketplaceMissing,
    MetricMissing,
    BodyHeadingLevelOne,
    OwnerPlaceholderPublished,
}
