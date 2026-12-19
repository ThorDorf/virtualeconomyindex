using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Features.Content.FrontMatter;

/// <summary>Checks every rule of the front matter table (specification section 9.1) in one place, with limits from <see cref="ContentFrontMatterOptions"/>.</summary>
public sealed class ContentFrontMatterValidator : IContentFrontMatterValidator
{
    private const string BodyKey = "body";
    private const string HeadingLevelOnePrefix = "# ";

    private static readonly TimeSpan RegularExpressionTimeout = TimeSpan.FromSeconds(1);

    private static readonly HashSet<ContentFileType> TypesWithTakeaways = [ContentFileType.Article, ContentFileType.Guide, ContentFileType.Update];

    private static readonly HashSet<ContentFileType> TypesWithSources =
        [ContentFileType.Article, ContentFileType.Guide, ContentFileType.Update, ContentFileType.Statistics];

    /// <summary>A glossary term may have no author (specification 9.1); an author page is the author, so it names none.</summary>
    private static readonly HashSet<ContentFileType> TypesWithoutRequiredAuthor = [ContentFileType.Glossary, ContentFileType.Author];

    private readonly ContentFrontMatterOptions options;
    private readonly Regex slugExpression;

    public ContentFrontMatterValidator(IOptions<ContentFrontMatterOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        this.options = options.Value;
        slugExpression = new Regex(this.options.SlugPattern, RegexOptions.CultureInvariant, RegularExpressionTimeout);
    }

    public IReadOnlyList<ContentValidationError> Validate(ContentFile file)
    {
        ArgumentNullException.ThrowIfNull(file);

        var frontMatter = file.FrontMatter;
        var errors = new List<ContentValidationError>();

        if (string.IsNullOrWhiteSpace(frontMatter.Title) || frontMatter.Title.Length > options.TitleMaximumLength)
        {
            errors.Add(new(ContentValidationRule.TitleLength, "title", $"The title must be 1 to {options.TitleMaximumLength} characters; it has {frontMatter.Title.Length}."));
        }

        if (frontMatter.Description.Length < options.DescriptionMinimumLength || frontMatter.Description.Length > options.DescriptionMaximumLength)
        {
            errors.Add(new(ContentValidationRule.DescriptionLength, "description", $"The description must be {options.DescriptionMinimumLength} to {options.DescriptionMaximumLength} characters; it has {frontMatter.Description.Length}."));
        }

        if (!slugExpression.IsMatch(frontMatter.Slug))
        {
            errors.Add(new(ContentValidationRule.SlugFormat, "slug", "The slug must be lower case words of letters and digits joined by single hyphens."));
        }

        if (TypesWithTakeaways.Contains(frontMatter.Type) && frontMatter.Takeaways.Count != options.TakeawayCount)
        {
            errors.Add(new(ContentValidationRule.TakeawayCount, "takeaways", $"A {Name(frontMatter.Type)} needs exactly {options.TakeawayCount} takeaways; it has {frontMatter.Takeaways.Count}."));
        }

        if (TypesWithSources.Contains(frontMatter.Type) && frontMatter.Sources.Count < options.SourceMinimumCount)
        {
            errors.Add(new(ContentValidationRule.SourceCount, "sources", $"A {Name(frontMatter.Type)} needs at least {options.SourceMinimumCount} sources; it has {frontMatter.Sources.Count}."));
        }

        if (!TypesWithoutRequiredAuthor.Contains(frontMatter.Type) && string.IsNullOrWhiteSpace(frontMatter.Author))
        {
            errors.Add(new(ContentValidationRule.AuthorMissing, "author", $"A {Name(frontMatter.Type)} needs an author."));
        }

        if (frontMatter.MachineAssisted
            && !string.IsNullOrWhiteSpace(frontMatter.Reviewer)
            && string.Equals(frontMatter.Reviewer, frontMatter.Author, StringComparison.Ordinal))
        {
            errors.Add(new(ContentValidationRule.ReviewerSameAsAuthor, "reviewer", "A machine-assisted text needs a reviewer who is not its author."));
        }

        if (frontMatter.Status == ContentStatus.Published)
        {
            if (string.IsNullOrWhiteSpace(frontMatter.Reviewer))
            {
                errors.Add(new(ContentValidationRule.PublishedFieldMissing, "reviewer", "A published file needs a reviewer."));
            }

            if (frontMatter.Reviewed is null)
            {
                errors.Add(new(ContentValidationRule.PublishedFieldMissing, "reviewed", "A published file needs the date of its review."));
            }

            if (frontMatter.Published is null)
            {
                errors.Add(new(ContentValidationRule.PublishedFieldMissing, "published", "A published file needs a publication date."));
            }
        }

        ValidateTypeSpecificKeys(frontMatter, errors);
        ValidateBody(file, errors);
        return errors;
    }

    private void ValidateTypeSpecificKeys(ContentFrontMatter frontMatter, List<ContentValidationError> errors)
    {
        if (frontMatter.Type == ContentFileType.Glossary)
        {
            if (string.IsNullOrWhiteSpace(frontMatter.Term))
            {
                errors.Add(new(ContentValidationRule.GlossaryTermMissing, "term", "A glossary file needs a term."));
            }

            if (string.IsNullOrWhiteSpace(frontMatter.ShortDefinition))
            {
                errors.Add(new(ContentValidationRule.GlossaryTermMissing, "short-definition", "A glossary file needs a short definition."));
            }
            else
            {
                var wordCount = frontMatter.ShortDefinition.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
                if (wordCount > options.ShortDefinitionMaximumWords)
                {
                    errors.Add(new(ContentValidationRule.ShortDefinitionTooLong, "short-definition", $"The short definition has {wordCount} words; the limit is {options.ShortDefinitionMaximumWords}."));
                }
            }
        }

        if (frontMatter.Type == ContentFileType.Marketplace && string.IsNullOrWhiteSpace(frontMatter.Marketplace))
        {
            errors.Add(new(ContentValidationRule.MarketplaceMissing, "marketplace", "A marketplace file needs the slug of its marketplace."));
        }

        if (frontMatter.Type == ContentFileType.Methodology && string.IsNullOrWhiteSpace(frontMatter.Metric))
        {
            errors.Add(new(ContentValidationRule.MetricMissing, "metric", "A methodology file needs its metric key."));
        }
    }

    private void ValidateBody(ContentFile file, List<ContentValidationError> errors)
    {
        var lineNumber = 0;
        foreach (var line in file.BodyMarkdown.Split('\n'))
        {
            lineNumber++;
            if (line.StartsWith(HeadingLevelOnePrefix, StringComparison.Ordinal))
            {
                errors.Add(new(ContentValidationRule.BodyHeadingLevelOne, BodyKey, $"Body line {lineNumber} starts a level-one heading; the title is the only H1."));
            }
        }

        if (file.FrontMatter.Status == ContentStatus.Published && ContainsOwnerPlaceholder(file))
        {
            errors.Add(new(ContentValidationRule.OwnerPlaceholderPublished, BodyKey, $"A published file must not contain '{options.OwnerPlaceholderMarker}'."));
        }
    }

    private bool ContainsOwnerPlaceholder(ContentFile file)
    {
        var frontMatter = file.FrontMatter;
        var texts = new List<string?>
        {
            file.BodyMarkdown, frontMatter.Title, frontMatter.WorkingTitle, frontMatter.Description, frontMatter.Term,
            frontMatter.ShortDefinition,
        };
        texts.AddRange(frontMatter.Takeaways);
        texts.AddRange(frontMatter.Sources.SelectMany(source => new[] { source.Title, source.Url }));
        texts.AddRange(frontMatter.Changelog.Select(entry => entry.Change));
        return texts.Any(text => text is not null && text.Contains(options.OwnerPlaceholderMarker, StringComparison.Ordinal));
    }

    private static string Name(ContentFileType type) => type.ToString().ToLowerInvariant();
}
