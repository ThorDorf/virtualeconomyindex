using System.Globalization;

namespace VirtualEconomyIndex.Web.Components.Formatting;

/// <summary>
/// The rules of design document sections 5.1 to 5.3, with the <c>en-US</c> culture and midpoints rounded away from zero.
/// The size class of an amount is decided after rounding, so a value that rounds up into the next class is printed
/// in that class (9,999.995 prints <c>$10,000</c>, not <c>$10,000.00</c>).
/// </summary>
public sealed class DisplayFormatter : IDisplayFormatter
{
    private const string EmDash = "\u2014";
    private const string EnDash = "\u2013";
    private const string MinusSign = "\u2212";
    private const int MaximumDecimalDigits = 28;

    private const decimal SmallPriceLimit = 0.01m;
    private const decimal FullDecimalsLimit = 10_000m;
    private const decimal CompactPriceStart = 100_000m;
    private const decimal Thousand = 1_000m;
    private const decimal Million = 1_000_000m;
    private const decimal Billion = 1_000_000_000m;
    private const decimal ChangePercentWholeNumberStart = 100m;
    private const decimal ChangePercentCeiling = 999m;
    private const long TableCountCompactStart = 1_000_000;
    private const long TileCountCompactStart = 10_000;

    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("en-US");

    private static readonly Dictionary<string, CurrencyStyle> CurrencyStyles = new(StringComparer.Ordinal)
    {
        ["USD"] = new("$", SymbolPlacement.Before),
        ["EUR"] = new("\u20AC", SymbolPlacement.Before),
        ["GBP"] = new("\u00A3", SymbolPlacement.Before),
        ["PLN"] = new("z\u0142", SymbolPlacement.AfterWithSpace),
        ["DKK"] = new("kr", SymbolPlacement.BeforeWithSpace),
        ["SEK"] = new("kr", SymbolPlacement.BeforeWithSpace),
        ["NOK"] = new("kr", SymbolPlacement.BeforeWithSpace),
    };

    public string FormatPrice(decimal? amount, string currencyCode = "USD")
    {
        if (amount is null)
        {
            return EmDash;
        }

        return WithCurrency(amount.Value, FormatPriceDigits(Math.Abs(amount.Value)), currencyCode);
    }

    public string FormatCompactPrice(decimal amount, string currencyCode = "USD")
    {
        var absolute = Math.Abs(amount);
        if (absolute < CompactPriceStart)
        {
            return FormatPrice(amount, currencyCode);
        }

        return WithCurrency(amount, FormatCompact(absolute, 1), currencyCode);
    }

    public string FormatPriceRange(decimal low, decimal high, string currencyCode = "USD") =>
        FormatPrice(low, currencyCode) + EnDash + FormatPrice(high, currencyCode);

    public string FormatSignedAmount(decimal amount, string currencyCode = "USD")
    {
        var digits = FormatPriceDigits(Math.Abs(amount));
        if (IsZeroText(digits))
        {
            return WithCurrency(0m, digits, currencyCode);
        }

        var sign = amount < 0 ? MinusSign : "+";
        return sign + WithCurrency(0m, digits, currencyCode);
    }

    public string FormatChangePercent(decimal? changePercent)
    {
        if (changePercent is null)
        {
            return EmDash;
        }

        var value = changePercent.Value;
        var absolute = Math.Abs(value);
        var rounded = Round(absolute, 1);
        if (rounded >= ChangePercentWholeNumberStart)
        {
            rounded = Round(absolute, 0);
            if (rounded > ChangePercentCeiling)
            {
                return value < 0 ? "<" + MinusSign + "999%" : ">+999%";
            }

            return Sign(value) + rounded.ToString("N0", Culture) + "%";
        }

        if (rounded == 0m)
        {
            return "0.0%";
        }

        return Sign(value) + rounded.ToString("N1", Culture) + "%";
    }

    public string FormatSharePercent(decimal percent)
    {
        var absolute = Math.Abs(percent);
        var sign = percent < 0 && Round(absolute, 2) != 0m ? MinusSign : string.Empty;
        var twoDecimals = Round(absolute, 2);
        var text = twoDecimals < 1m
            ? twoDecimals.ToString("N2", Culture)
            : Round(absolute, 1).ToString("N1", Culture);
        return sign + text + "%";
    }

    public string FormatCount(long count, CountContext context)
    {
        var compactStart = context switch
        {
            CountContext.Table => TableCountCompactStart,
            CountContext.Tile => TileCountCompactStart,
            _ => throw new ArgumentOutOfRangeException(nameof(context), context, "Unknown count context."),
        };

        var negative = count < 0;
        var absolute = negative ? -(decimal)count : count;
        var text = absolute < compactStart
            ? absolute.ToString("N0", Culture)
            : FormatCompact(absolute, 1);
        return (negative ? MinusSign : string.Empty) + text;
    }

    public string FormatMarketValue(decimal amount, string currencyCode = "USD")
    {
        var absolute = Math.Abs(amount);
        if (Round(absolute, 0) < Million)
        {
            return FormatPrice(amount, currencyCode);
        }

        var millions = Round(absolute / Million, 1);
        var text = millions >= Thousand
            ? Round(absolute / Billion, 2).ToString("N2", Culture) + "B"
            : millions.ToString("N1", Culture) + "M";
        return WithCurrency(amount, text, currencyCode);
    }

    public string FormatIndexValue(decimal value)
    {
        var rounded = Round(Math.Abs(value), 2);
        var sign = value < 0 && rounded != 0m ? MinusSign : string.Empty;
        return sign + rounded.ToString("N2", Culture);
    }

    public string FormatFloatValue(decimal value)
    {
        var rounded = Round(Math.Abs(value), 6);
        var sign = value < 0 && rounded != 0m ? MinusSign : string.Empty;
        var text = rounded.ToString("F6", Culture).TrimEnd('0');
        var decimalPoint = text.IndexOf('.', StringComparison.Ordinal);
        var missingDigits = 2 - (text.Length - decimalPoint - 1);
        if (missingDigits > 0)
        {
            text += new string('0', missingDigits);
        }

        return sign + text;
    }

    public string FormatInvariantAmount(decimal amount)
    {
        var absolute = Math.Abs(amount);
        string text;
        if (absolute != 0m && absolute < SmallPriceLimit)
        {
            text = FormatSignificantDigits(absolute, CultureInfo.InvariantCulture);
        }
        else
        {
            text = Round(absolute, 2).ToString("F2", CultureInfo.InvariantCulture);
        }

        return amount < 0 && !IsZeroText(text) ? "-" + text : text;
    }

    private static string FormatPriceDigits(decimal absolute)
    {
        if (absolute != 0m && absolute < SmallPriceLimit)
        {
            return FormatSignificantDigits(absolute, Culture);
        }

        var rounded = Round(absolute, 2);
        return rounded >= FullDecimalsLimit
            ? Round(absolute, 0).ToString("N0", Culture)
            : rounded.ToString("N2", Culture);
    }

    /// <summary>Four significant digits, trailing zeros dropped: 0.0004312 stays, 0.00400049 becomes 0.004.</summary>
    private static string FormatSignificantDigits(decimal absolute, CultureInfo culture)
    {
        var decimals = 0;
        var scaled = absolute;
        while (scaled < 1000m && decimals < MaximumDecimalDigits)
        {
            scaled *= 10m;
            decimals++;
        }

        var rounded = Round(absolute, Math.Min(decimals, MaximumDecimalDigits));
        var text = rounded.ToString("F" + MaximumDecimalDigits.ToString(CultureInfo.InvariantCulture), culture)
            .TrimEnd('0');
        text = text.TrimEnd('.');
        return text.Length == 0 ? "0" : text;
    }

    /// <summary>
    /// Compact form with K, M or B and the given number of decimals; a value that rounds up into the next unit
    /// (999,950 with one decimal) moves to that unit.
    /// </summary>
    private static string FormatCompact(decimal absolute, int decimals)
    {
        var units = new (decimal Size, string Suffix)[] { (Thousand, "K"), (Million, "M"), (Billion, "B") };
        var index = 0;
        for (var candidate = units.Length - 1; candidate > 0; candidate--)
        {
            if (absolute >= units[candidate].Size)
            {
                index = candidate;
                break;
            }
        }

        while (index < units.Length - 1 && Round(absolute / units[index].Size, decimals) >= Thousand)
        {
            index++;
        }

        var scaled = Round(absolute / units[index].Size, decimals);
        return scaled.ToString("N" + decimals.ToString(CultureInfo.InvariantCulture), Culture) + units[index].Suffix;
    }

    private static string WithCurrency(decimal amount, string digits, string currencyCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(currencyCode);

        var code = currencyCode.Trim().ToUpperInvariant();
        var negative = amount < 0 && !IsZeroText(digits);
        var minus = negative ? MinusSign : string.Empty;
        if (!CurrencyStyles.TryGetValue(code, out var style))
        {
            return minus + digits + " " + code;
        }

        return style.Placement switch
        {
            SymbolPlacement.Before => minus + style.Symbol + digits,
            SymbolPlacement.BeforeWithSpace => minus + style.Symbol + " " + digits,
            _ => minus + digits + " " + style.Symbol,
        };
    }

    private static string Sign(decimal value) => value < 0 ? MinusSign : "+";

    private static decimal Round(decimal value, int decimals) =>
        Math.Round(value, decimals, MidpointRounding.AwayFromZero);

    private static bool IsZeroText(string text) => text.All(character => character is '0' or '.' or ',');

    private enum SymbolPlacement
    {
        Before,
        BeforeWithSpace,
        AfterWithSpace,
    }

    private sealed record CurrencyStyle(string Symbol, SymbolPlacement Placement);
}
