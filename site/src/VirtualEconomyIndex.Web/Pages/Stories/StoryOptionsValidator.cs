using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Pages.Stories;

/// <summary>Fails the start of the site when a story lacks one of its texts, because annotations do not reach into a dictionary.</summary>
public sealed class StoryOptionsValidator : IValidateOptions<StoryOptions>
{
    public ValidateOptionsResult Validate(string? name, StoryOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var failures = new List<string>();
        foreach (var (slug, story) in options.Items)
        {
            var results = new List<ValidationResult>();
            if (!Validator.TryValidateObject(story, new ValidationContext(story), results, validateAllProperties: true))
            {
                failures.AddRange(results.Select(result => $"{StoryOptions.SectionName}:{nameof(StoryOptions.Items)}:{slug}: {result.ErrorMessage}"));
            }

            if (string.IsNullOrEmpty(story.ActionText) != string.IsNullOrEmpty(story.ActionPath))
            {
                failures.Add($"{StoryOptions.SectionName}:{nameof(StoryOptions.Items)}:{slug}: give both {nameof(Story.ActionText)} and {nameof(Story.ActionPath)}, or neither.");
            }
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
