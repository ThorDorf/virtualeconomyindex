using System.Globalization;
using System.Text;

namespace VirtualEconomyIndex.Domain.Slugs;

/// <summary>
/// Generates URL slugs from display names by the rules of data model section 4 (decision URL-5).
/// </summary>
public static class SlugGenerator
{
    /// <summary>
    /// Top-level category slugs that a category may not use, because the URL scheme already uses them.
    /// </summary>
    public static readonly IReadOnlySet<string> ReservedTopLevelCategorySlugs = new HashSet<string>(StringComparer.Ordinal)
    {
        "items",
        "cases",
        "collections",
        "movers",
        "updates",
        "tools",
        "all-items",
    };

    private const string Hyphen = "-";

    /// <summary>
    /// Generates the slug of a display name. A name without Latin letters or digits falls back to
    /// <c>&lt;entity-type&gt;-&lt;identifier&gt;</c>.
    /// </summary>
    /// <param name="displayName">The name as shown to visitors, for example <c>AK-47 | Redline</c>.</param>
    /// <param name="entityTypeName">The entity type, for example <c>Item</c>; used only by the fallback.</param>
    /// <param name="identifier">The entity identifier; used only by the fallback.</param>
    /// <returns>A valid slug.</returns>
    public static Slug Generate(string displayName, string entityTypeName, long identifier)
    {
        ArgumentNullException.ThrowIfNull(displayName);
        ArgumentNullException.ThrowIfNull(entityTypeName);

        // 1. Unicode form D, then remove combining marks (ö becomes o).
        var decomposed = displayName.Normalize(NormalizationForm.FormD);
        var withoutMarks = new StringBuilder(decomposed.Length);
        foreach (var character in decomposed)
        {
            if (!IsCombiningMark(character))
            {
                withoutMarks.Append(character);
            }
        }

        // 2. Lower-case with the invariant culture.
        var lowered = withoutMarks.ToString().ToLower(CultureInfo.InvariantCulture);

        // 3. Remove ™, ★, ' and ’; replace & with "and".
        var symbolsHandled = lowered
            .Replace("™", string.Empty, StringComparison.Ordinal)
            .Replace("★", string.Empty, StringComparison.Ordinal)
            .Replace("'", string.Empty, StringComparison.Ordinal)
            .Replace("’", string.Empty, StringComparison.Ordinal)
            .Replace("&", "and", StringComparison.Ordinal);

        // 4. Every run of characters outside a-z and 0-9 becomes one hyphen.
        var hyphenated = new StringBuilder(symbolsHandled.Length);
        foreach (var character in symbolsHandled)
        {
            if ((character >= 'a' && character <= 'z') || (character >= '0' && character <= '9'))
            {
                hyphenated.Append(character);
            }
            else if (hyphenated.Length > 0 && hyphenated[^1] != '-')
            {
                hyphenated.Append('-');
            }
        }

        // 5. Trim hyphens, then cut at 80 characters on a hyphen boundary.
        var trimmed = hyphenated.ToString().Trim('-');
        var cut = CutAtHyphenBoundary(trimmed, Slug.MaximumLength).Trim('-');

        // 6. Empty result: fall back to entity type and identifier.
        if (cut.Length == 0)
        {
            var fallback = $"{entityTypeName.ToLower(CultureInfo.InvariantCulture)}-{identifier.ToString(CultureInfo.InvariantCulture)}";
            return new Slug(fallback);
        }

        return new Slug(cut);
    }

    /// <summary>
    /// Appends a numeric suffix (<c>-2</c>, <c>-3</c>, …) to a slug, cutting the base at a hyphen boundary
    /// so the result stays within 80 characters.
    /// </summary>
    /// <param name="slug">The slug that collided.</param>
    /// <param name="number">The suffix number.</param>
    /// <returns>The slug with the suffix.</returns>
    public static Slug WithSuffix(Slug slug, int number)
    {
        var suffix = Hyphen + number.ToString(CultureInfo.InvariantCulture);
        var baseText = CutAtHyphenBoundary(slug.Value, Slug.MaximumLength - suffix.Length).Trim('-');
        return new Slug(baseText + suffix);
    }

    /// <summary>
    /// Returns whether the slug is one of the reserved top-level category slugs.
    /// </summary>
    /// <param name="slug">The candidate slug.</param>
    public static bool IsReservedTopLevelCategorySlug(Slug slug) => ReservedTopLevelCategorySlugs.Contains(slug.Value);

    private static string CutAtHyphenBoundary(string text, int maximumLength)
    {
        if (text.Length <= maximumLength)
        {
            return text;
        }

        var candidate = text[..maximumLength];
        if (text[maximumLength] == '-')
        {
            return candidate;
        }

        var lastHyphen = candidate.LastIndexOf('-');
        return lastHyphen > 0 ? candidate[..lastHyphen] : candidate;
    }

    private static bool IsCombiningMark(char character)
    {
        var category = CharUnicodeInfo.GetUnicodeCategory(character);
        return category is UnicodeCategory.NonSpacingMark
            or UnicodeCategory.SpacingCombiningMark
            or UnicodeCategory.EnclosingMark;
    }
}
