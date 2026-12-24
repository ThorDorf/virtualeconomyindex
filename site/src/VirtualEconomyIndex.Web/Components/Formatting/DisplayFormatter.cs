using System.Globalization;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.Stage;

namespace VirtualEconomyIndex.Web.Components.Formatting;

/// <summary>
/// The rules of design document sections 5.1 to 5.3, with the <c>en-US</c> culture and midpoints rounded away from zero.
/// The size class of an amount is decided after rounding, so a value that rounds up into the next class is printed
/// in that class (9,999.995 prints <c>$10,000</c>, not <c>$10,000.00</c>).
/// Dates, relative time, missing values, change direction and freshness follow sections 5.4 to 5.6; every point in
/// time is converted to Coordinated Universal Time first.
/// </summary>
public sealed class DisplayFormatter : IDisplayFormatter
{
    private const string EmDash = "\u2014";
    private const string EnDash = "\u2013";
    private const string MinusSign = "\u2212";
    private const int MaximumDecimalDigits = 28;

    private const decimal SmallPriceLimit = 0.01m;
    private const decimal FullDecimalsLimit = 10_000m;
    private const string DefaultCurrencyCode = "USD";
    private const decimal CompactPriceStart = 100_000m;
    private const decimal Thousand = 1_000m;
    private const decimal Million = 1_000_000m;
    private const decimal Billion = 1_000_000_000m;
    private const decimal Trillion = 1_000_000_000_000m;
    private const decimal ChangePercentWholeNumberStart = 100m;
    private const decimal ChangePercentCeiling = 999m;
    private const long TableCountCompactStart = 1_000_000;
    private const long TileCountCompactStart = 10_000;

    private const int SecondsPerMinute = 60;
    private const int MinutesPerHour = 60;
    private const int HoursPerDay = 24;
    private const int DaysBeforeDateIsShown = 7;

    /// <summary>The prices of Guild Wars 2 are stored in copper: 100 copper are 1 silver, 100 silver are 1 gold.</summary>
    internal const string CopperCode = "GWCOPPER";
    private const decimal CopperPerSilver = 100m;
    internal const decimal CopperPerGold = 10_000m;
    private const decimal GoldOnlyStart = 100m;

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
        ["OSRSCOINS"] = new("gp", SymbolPlacement.AfterWithSpace, HasDecimals: false),
        ["RSCOINS"] = new("gp", SymbolPlacement.AfterWithSpace, HasDecimals: false),
        ["FFXIVGIL"] = new("gil", SymbolPlacement.AfterWithSpace, HasDecimals: false),
        ["EVEISK"] = new("ISK", SymbolPlacement.AfterWithSpace),
        ["PLATINUM"] = new("platinum", SymbolPlacement.AfterWithSpace, HasDecimals: false),
        ["POECHAOS"] = new("chaos", SymbolPlacement.AfterWithSpace),
        ["POEEXALTED"] = new("exalted", SymbolPlacement.AfterWithSpace),
        ["ALBSILVER"] = new("silver", SymbolPlacement.AfterWithSpace, HasDecimals: false),
        ["SKYCOINS"] = new("coins", SymbolPlacement.AfterWithSpace),
    };

    private readonly IStringLocalizer<DisplayFormatter> localizer;
    private readonly FreshnessOptions freshnessOptions;
    private readonly IPageCurrency? pageCurrency;

    public DisplayFormatter(IStringLocalizer<DisplayFormatter> localizer, IOptions<FreshnessOptions> freshnessOptions, IPageCurrency? pageCurrency = null)
    {
        ArgumentNullException.ThrowIfNull(localizer);
        ArgumentNullException.ThrowIfNull(freshnessOptions);

        this.localizer = localizer;
        this.freshnessOptions = freshnessOptions.Value;
        this.pageCurrency = pageCurrency;
    }

    public string? GameCurrencyCode => pageCurrency?.GameCurrencyCode;

    public bool PricesAreConvertible => GameCurrencyCode is null;

    public StageNumberFormat PageNumberFormat =>
        GameCurrencyCode == CopperCode ? StageNumberFormat.Copper
        : GameCurrencyCode is { } code && CurrencyStyles.TryGetValue(code, out var style)
            ? new StageNumberFormat(Decimals: style.HasDecimals ? 2 : 0, Suffix: " " + style.Symbol)
            : StageNumberFormat.Dollars;

    public string FormatPrice(decimal? amount, string? currencyCode = null)
    {
        if (amount is null)
        {
            return EmDash;
        }

        if (CodeOrPageCurrency(currencyCode) == CopperCode)
        {
            return (amount < 0m && Round(amount.Value, 0) != 0m ? MinusSign : string.Empty) + FormatCopper(Math.Abs(amount.Value));
        }

        return WithCurrency(amount.Value, FormatPriceDigits(Math.Abs(amount.Value), currencyCode), currencyCode);
    }

    public string FormatCompactPrice(decimal amount, string? currencyCode = null)
    {
        var absolute = Math.Abs(amount);
        if (absolute < CompactPriceStart)
        {
            return FormatPrice(amount, currencyCode);
        }

        if (CodeOrPageCurrency(currencyCode) == CopperCode)
        {
            // "2.5M gold" and never "2.5Mg", which reads as a weight.
            return absolute < CopperPerGold * Million
                ? FormatPrice(amount, currencyCode)
                : (amount < 0m ? MinusSign : string.Empty) + FormatCompact(absolute / CopperPerGold, 1) + " gold";
        }

        return WithCurrency(amount, FormatCompact(absolute, 1), currencyCode);
    }

    public string FormatPriceRange(decimal low, decimal high, string? currencyCode = null) =>
        FormatPrice(low, currencyCode) + EnDash + FormatPrice(high, currencyCode);

    public string FormatSignedAmount(decimal amount, string? currencyCode = null)
    {
        if (CodeOrPageCurrency(currencyCode) == CopperCode)
        {
            return (Round(amount, 0) == 0m ? string.Empty : Sign(amount)) + FormatCopper(Math.Abs(amount));
        }

        var digits = FormatPriceDigits(Math.Abs(amount), currencyCode);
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
        if (percent == 0m)
        {
            return "0%";
        }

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

    public string FormatMarketValue(decimal amount, string? currencyCode = null)
    {
        if (CodeOrPageCurrency(currencyCode) == CopperCode)
        {
            return FormatCompactPrice(amount, currencyCode);
        }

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

    public string FormatDate(DateTimeOffset value) =>
        value.ToUniversalTime().ToString("d MMM yyyy", Culture);

    public string FormatDateTime(DateTimeOffset value) =>
        value.ToUniversalTime().ToString("d MMM yyyy, HH:mm", Culture) + " UTC";

    public string FormatAxisDate(DateTimeOffset value) =>
        value.ToUniversalTime().ToString("d MMM", Culture);

    public string FormatAxisMonth(DateTimeOffset value) =>
        value.ToUniversalTime().ToString("MMM yyyy", Culture);

    public string FormatIsoDateTime(DateTimeOffset value) =>
        value.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

    public string FormatRelativeTime(DateTimeOffset value, DateTimeOffset now)
    {
        var age = now.ToUniversalTime() - value.ToUniversalTime();
        if (age < TimeSpan.Zero)
        {
            return FormatDate(value);
        }

        if (age < TimeSpan.FromSeconds(SecondsPerMinute))
        {
            return localizer["JustNow"].Value;
        }

        if (age < TimeSpan.FromMinutes(MinutesPerHour))
        {
            return Count(age.TotalMinutes, "MinutesAgoOne", "MinutesAgoMany");
        }

        if (age < TimeSpan.FromHours(HoursPerDay))
        {
            return Count(age.TotalHours, "HoursAgoOne", "HoursAgoMany");
        }

        if (age < TimeSpan.FromDays(DaysBeforeDateIsShown))
        {
            return Count(age.TotalDays, "DaysAgoOne", "DaysAgoMany");
        }

        return FormatDate(value);
    }

    public ChangeDirection GetChangeDirection(decimal? changePercent)
    {
        if (changePercent is null)
        {
            return ChangeDirection.Missing;
        }

        var rounded = Round(changePercent.Value, 1);
        if (rounded > 0m)
        {
            return ChangeDirection.Gain;
        }

        return rounded < 0m ? ChangeDirection.Loss : ChangeDirection.Neutral;
    }

    public IHtmlContent MissingValueHtml()
    {
        var hiddenText = HtmlEncoder.Default.Encode(localizer["NoData"].Value);
        return new HtmlString(
            "<span class=\"missing-value\" aria-hidden=\"true\">" + EmDash + "</span>"
            + "<span class=\"visually-hidden\">" + hiddenText + "</span>");
    }

    public FreshnessLevel GetFreshnessLevel(DateTimeOffset observedAt, DateTimeOffset now)
    {
        var age = now.ToUniversalTime() - observedAt.ToUniversalTime();
        if (age >= TimeSpan.FromMinutes(freshnessOptions.StaleAfterMinutes))
        {
            return FreshnessLevel.Stale;
        }

        return age >= TimeSpan.FromMinutes(freshnessOptions.AgeingAfterMinutes)
            ? FreshnessLevel.Ageing
            : FreshnessLevel.Fresh;
    }

    /// <summary>The whole number of units (rounded down) in the singular phrase when it is 1, otherwise in the plural phrase.</summary>
    private string Count(double units, string singularKey, string pluralKey)
    {
        var whole = (long)Math.Floor(units);
        return whole == 1
            ? localizer[singularKey].Value
            : localizer[pluralKey, whole.ToString("N0", Culture)].Value;
    }

    private string FormatPriceDigits(decimal absolute, string? currencyCode)
    {
        if (CurrencyStyles.TryGetValue(CodeOrPageCurrency(currencyCode), out var style) && !style.HasDecimals)
        {
            return Round(absolute, 0).ToString("N0", Culture);
        }

        if (absolute != 0m && absolute < SmallPriceLimit)
        {
            return FormatSignificantDigits(absolute, Culture);
        }

        var rounded = Round(absolute, 2);
        return rounded >= FullDecimalsLimit
            ? Round(absolute, 0).ToString("N0", Culture)
            : rounded.ToString("N2", Culture);
    }

    /// <summary>The coins as the game shows them, without the empty ones: "2g 9s 99c", "19s 98c"; from a hundred gold on only the gold.</summary>
    private static string FormatCopper(decimal absolute)
    {
        var copper = Round(absolute, 0);
        if (copper >= CopperPerGold * GoldOnlyStart)
        {
            return Round(copper / CopperPerGold, 0).ToString("N0", Culture) + "g";
        }

        var coins = new[]
        {
            (Count: Math.Floor(copper / CopperPerGold), Name: "g"),
            (Count: Math.Floor(copper / CopperPerSilver) % CopperPerSilver, Name: "s"),
            (Count: copper % CopperPerSilver, Name: "c"),
        };
        return copper == 0m
            ? "0c"
            : string.Join(' ', coins.Where(coin => coin.Count > 0m).Select(coin => coin.Count.ToString("N0", Culture) + coin.Name));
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
        var units = new (decimal Size, string Suffix)[] { (Thousand, "K"), (Million, "M"), (Billion, "B"), (Trillion, "T") };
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

    private string CodeOrPageCurrency(string? currencyCode)
    {
        var code = currencyCode ?? pageCurrency?.GameCurrencyCode ?? DefaultCurrencyCode;
        ArgumentException.ThrowIfNullOrWhiteSpace(code, nameof(currencyCode));
        return code.Trim().ToUpperInvariant();
    }

    private string WithCurrency(decimal amount, string digits, string? currencyCode)
    {
        var code = CodeOrPageCurrency(currencyCode);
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

    private sealed record CurrencyStyle(string Symbol, SymbolPlacement Placement, bool HasDecimals = true);
}
