using System.Globalization;
using VirtualEconomyIndex.Domain.Calculators.Shared;

namespace VirtualEconomyIndex.Web.Pages.Tools.Shared;

/// <summary>Parses the query string values of tool pages. A page model calls these; model binding never converts a value.</summary>
public static class ToolInputReader
{
    private const int MaximumFloatDecimals = 6;
    private const int MaximumSlugLength = 120;
    private const int MaximumIntegerLength = 10;

    /// <summary>Reads an amount in dollars as cents, from <paramref name="minimumCents"/> to <see cref="MoneyAmountParser.MaximumCents"/>.</summary>
    public static bool TryReadMoney(string? text, long minimumCents, out long cents)
    {
        if (MoneyAmountParser.TryParseCents(text, out cents) && cents >= minimumCents && cents <= MoneyAmountParser.MaximumCents)
        {
            return true;
        }

        cents = 0;
        return false;
    }

    /// <summary>Reads a whole number from <paramref name="minimum"/> to <paramref name="maximum"/>; an empty text gives <paramref name="defaultValue"/>.</summary>
    public static bool TryReadInteger(string? text, int minimum, int maximum, int defaultValue, out int value)
    {
        var trimmed = text?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            value = defaultValue;
            return true;
        }

        if (trimmed.Length <= MaximumIntegerLength
            && trimmed.All(character => character is >= '0' and <= '9')
            && int.TryParse(trimmed, NumberStyles.None, CultureInfo.InvariantCulture, out value)
            && value >= minimum
            && value <= maximum)
        {
            return true;
        }

        value = 0;
        return false;
    }

    /// <summary>Reads a decimal from 0 to 1 with a dot or a comma and at most six decimals.</summary>
    public static bool TryReadFloat(string? text, out decimal value)
    {
        value = 0m;
        var trimmed = text?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return false;
        }

        var separatorIndex = -1;
        var sawDigit = false;
        for (var index = 0; index < trimmed.Length; index++)
        {
            var character = trimmed[index];
            if (character is '.' or ',')
            {
                if (separatorIndex >= 0)
                {
                    return false;
                }

                separatorIndex = index;
            }
            else if (character is >= '0' and <= '9')
            {
                sawDigit = true;
            }
            else
            {
                return false;
            }
        }

        if (!sawDigit)
        {
            return false;
        }

        if (separatorIndex >= 0 && trimmed.Length - separatorIndex - 1 > MaximumFloatDecimals)
        {
            return false;
        }

        var normalised = trimmed.Replace(',', '.');
        if (!decimal.TryParse(normalised, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var parsed)
            || parsed < 0m
            || parsed > 1m)
        {
            return false;
        }

        value = parsed;
        return true;
    }

    /// <summary>Reads a slug of lower-case letters, digits and hyphens, at most 120 characters.</summary>
    public static bool TryReadSlug(string? text, out string slug)
    {
        slug = string.Empty;
        if (string.IsNullOrEmpty(text) || text.Length > MaximumSlugLength)
        {
            return false;
        }

        foreach (var character in text)
        {
            if (character is not ((>= 'a' and <= 'z') or (>= '0' and <= '9') or '-'))
            {
                return false;
            }
        }

        slug = text;
        return true;
    }
}
