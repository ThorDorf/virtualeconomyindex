namespace VirtualEconomyIndex.Web.Seo.Patterns;

/// <summary>Builds the title, meta description and H1 of a page type from formatted values (playbook sections 3.1 and 3.2).</summary>
public interface IPagePatternBuilder
{
    /// <summary>
    /// The first of the three title patterns that fits 60 characters (with the page suffix from page 2); the brand suffix
    /// is added only when the result stays within 60. Throws <see cref="KeyNotFoundException"/> naming a missing token.
    /// </summary>
    string BuildTitle(PagePatternType type, IReadOnlyDictionary<string, string> values, int pageNumber = 1);

    /// <summary>Applies the page and brand suffix rules to a hand-written title (home, tool and article pages).</summary>
    string FinishHandWrittenTitle(string title, int pageNumber = 1);

    /// <summary>A description of 120 to 155 characters.</summary>
    string BuildDescription(PagePatternType type, IReadOnlyDictionary<string, string> values);

    string BuildHeading(PagePatternType type, IReadOnlyDictionary<string, string> values);
}
