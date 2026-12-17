namespace VirtualEconomyIndex.Domain.Slugs;

/// <summary>
/// A URL path segment: lower-case letters and digits separated by single hyphens, at most 80 characters (decision URL-5).
/// </summary>
public readonly record struct Slug
{
    /// <summary>
    /// The longest slug length in characters.
    /// </summary>
    public const int MaximumLength = 80;

    /// <summary>
    /// Creates a slug.
    /// </summary>
    /// <param name="value">The slug text.</param>
    /// <exception cref="ArgumentException">The value is not a valid slug.</exception>
    public Slug(string value)
    {
        if (value is null || !IsValid(value))
        {
            throw new ArgumentException(
                $"The value '{value}' is not a valid slug: lower-case letters and digits separated by single hyphens, at most {MaximumLength} characters.",
                nameof(value));
        }

        Value = value;
    }

    /// <summary>
    /// The slug text.
    /// </summary>
    public string Value { get; }

    /// <inheritdoc />
    public override string ToString() => Value;

    private static bool IsValid(string candidate)
    {
        if (candidate.Length is 0 or > MaximumLength)
        {
            return false;
        }

        var previousWasHyphen = true;
        foreach (var character in candidate)
        {
            if (character == '-')
            {
                if (previousWasHyphen)
                {
                    return false;
                }

                previousWasHyphen = true;
                continue;
            }

            if (!((character >= 'a' && character <= 'z') || (character >= '0' && character <= '9')))
            {
                return false;
            }

            previousWasHyphen = false;
        }

        return !previousWasHyphen;
    }
}
