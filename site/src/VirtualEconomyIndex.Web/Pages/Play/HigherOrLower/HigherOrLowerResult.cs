namespace VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;

/// <summary>
/// A finished daily round as a link carries it: one digit per question, 1 for a right answer. It says nothing about the
/// answers themselves, so whoever opens the link can still play the round.
/// </summary>
public static class HigherOrLowerResult
{
    private const char Right = '1';
    private const char Wrong = '0';

    public static string Write(IEnumerable<bool> outcomes)
    {
        ArgumentNullException.ThrowIfNull(outcomes);
        return string.Concat(outcomes.Select(outcome => outcome ? Right : Wrong));
    }

    /// <summary>The outcomes, or null when <paramref name="value"/> is not the result of a round with <paramref name="questionCount"/> questions.</summary>
    public static IReadOnlyList<bool>? TryRead(string? value, int questionCount) =>
        value is null || value.Length != questionCount || value.Any(digit => digit is not (Right or Wrong))
            ? null
            : [.. value.Select(digit => digit == Right)];
}
