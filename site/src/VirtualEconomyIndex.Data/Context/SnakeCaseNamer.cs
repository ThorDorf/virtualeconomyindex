using System.Text;

namespace VirtualEconomyIndex.Data.Context;

/// <summary>
/// Converts a PascalCase or camelCase name to <c>snake_case</c> (data model section 0):
/// <c>ObservedAtUtc</c> becomes <c>observed_at_utc</c>, <c>SalesCountLast24Hours</c> becomes
/// <c>sales_count_last_24_hours</c> and <c>HTMLPath</c> becomes <c>html_path</c>.
/// A run of digits is a word of its own. Spaces, hyphens and underscores are word separators.
/// </summary>
public static class SnakeCaseNamer
{
    private const char Separator = '_';

    public static string ToSnakeCase(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var builder = new StringBuilder(name.Length + 8);
        for (var position = 0; position < name.Length; position++)
        {
            var character = name[position];
            if (IsWordSeparator(character))
            {
                AppendSeparator(builder);
                continue;
            }

            if (position > 0 && StartsNewWord(name, position))
            {
                AppendSeparator(builder);
            }

            builder.Append(char.ToLowerInvariant(character));
        }

        var result = builder.ToString().Trim(Separator);
        if (result.Length == 0)
        {
            throw new ArgumentException($"The name '{name}' has no letters or digits.", nameof(name));
        }

        return result;
    }

    private static bool IsWordSeparator(char character)
    {
        return character is Separator or ' ' or '-';
    }

    private static void AppendSeparator(StringBuilder builder)
    {
        if (builder.Length > 0 && builder[^1] != Separator)
        {
            builder.Append(Separator);
        }
    }

    private static bool StartsNewWord(string name, int position)
    {
        var previous = name[position - 1];
        var current = name[position];
        var hasNext = position + 1 < name.Length;

        if (char.IsUpper(current))
        {
            // "observedAt" -> "observed_at", "Last24Hours" -> "last_24_hours".
            if (char.IsLower(previous) || char.IsDigit(previous))
            {
                return true;
            }

            // The last capital of an acronym followed by a lower-case letter starts a word: "HTMLPath" -> "html_path".
            return char.IsUpper(previous) && hasNext && char.IsLower(name[position + 1]);
        }

        // A run of digits after a letter is a word of its own: "Last24" -> "last_24".
        return char.IsDigit(current) && char.IsLetter(previous);
    }
}
