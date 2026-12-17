namespace VirtualEconomyIndex.Domain.Calculators.Shared;

/// <summary>
/// Parses a money text typed by a visitor into integer United States cents, without any floating-point arithmetic.
/// Accepted form: an optional leading dollar sign, digits, and at most one decimal separator (a dot or a comma)
/// followed by at most two digits. Thousands separators, signs and exponents are rejected.
/// </summary>
public static class MoneyAmountParser
{
    /// <summary>The smallest accepted amount, one cent (0.01 dollars).</summary>
    public const long MinimumCents = 1;

    /// <summary>The largest accepted amount, 1,000,000.00 dollars.</summary>
    public const long MaximumCents = 100_000_000;

    private const int MaximumIntegerDigits = 15;

    /// <summary>
    /// Tries to parse a money text into cents. Returns <c>false</c> for a null, empty or malformed text.
    /// The result is not range checked; use <see cref="IsInRange"/> for that.
    /// </summary>
    public static bool TryParseCents(string? text, out long cents)
    {
        cents = 0;
        if (text is null)
        {
            return false;
        }

        var remaining = text.Trim();
        if (remaining.StartsWith('$'))
        {
            remaining = remaining[1..];
        }

        long integerPart = 0;
        long fractionPart = 0;
        var integerDigitCount = 0;
        var fractionDigitCount = 0;
        var sawSeparator = false;
        var sawAnyDigit = false;

        foreach (var character in remaining)
        {
            if (character is '.' or ',')
            {
                if (sawSeparator)
                {
                    return false;
                }

                sawSeparator = true;
                continue;
            }

            if (character is < '0' or > '9')
            {
                return false;
            }

            sawAnyDigit = true;
            var digit = character - '0';
            if (!sawSeparator)
            {
                integerDigitCount++;
                if (integerDigitCount > MaximumIntegerDigits)
                {
                    return false;
                }

                integerPart = integerPart * 10 + digit;
            }
            else
            {
                fractionDigitCount++;
                if (fractionDigitCount > 2)
                {
                    return false;
                }

                fractionPart = fractionPart * 10 + digit;
            }
        }

        if (!sawAnyDigit)
        {
            return false;
        }

        if (fractionDigitCount == 1)
        {
            fractionPart *= 10;
        }

        cents = integerPart * 100 + fractionPart;
        return true;
    }

    /// <summary>Whether an amount in cents is within 0.01 to 1,000,000.00 dollars, both ends inclusive.</summary>
    public static bool IsInRange(long cents)
    {
        return cents >= MinimumCents && cents <= MaximumCents;
    }
}
