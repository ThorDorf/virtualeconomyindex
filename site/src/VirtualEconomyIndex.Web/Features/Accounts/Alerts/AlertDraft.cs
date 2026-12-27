using System.Globalization;
using Microsoft.AspNetCore.WebUtilities;
using VirtualEconomyIndex.Data.AccountServices.AlertItems;
using VirtualEconomyIndex.Domain.Accounts;

namespace VirtualEconomyIndex.Web.Features.Accounts.Alerts;

/// <summary>
/// An alert as it was filled in, still as text. The form posts it, and a sign-in link carries it in its return path, so that one
/// press on the link signs in and saves the alert.
/// </summary>
/// <param name="ItemPath">The path of the item, version or case page.</param>
/// <param name="ChoiceKey">A key of <see cref="AlertChoice"/>.</param>
/// <param name="Threshold">The price or the percentage as typed.</param>
/// <param name="UsesLowestAsk">True for the lowest listing, false for the typical price.</param>
/// <param name="IsRepeating">True to keep watching after the first email.</param>
public sealed record AlertDraft(string? ItemPath, string? ChoiceKey, string? Threshold, bool UsesLowestAsk = false, bool IsRepeating = false)
{
    public const string ItemParameter = "item";
    public const string ChoiceParameter = "when";
    public const string ThresholdParameter = "value";
    public const string BasisParameter = "basis";
    public const string RepeatingParameter = "repeat";

    /// <summary>The choice "at this price": it falls or rises to it, depending on the price now (<see cref="Towards"/>).</summary>
    public const string PriceValue = "price";

    public const string LowestAskValue = "lowest";
    public const string TypicalValue = "typical";
    private const string TrueValue = "true";

    private const int MaximumThresholdLength = 20;
    private const int MaximumDecimals = 4;
    private const decimal MaximumPrice = 100_000_000_000m;
    private const decimal MaximumRisePercent = 1000m;
    private const decimal MaximumFallPercent = 99m;

    /// <summary>The condition, or null when none was chosen.</summary>
    public AlertChoice? Choice => AlertChoice.Find(ChoiceKey);

    /// <summary>What the alert compares: a percentage is always that of the typical price.</summary>
    public AlertPriceBasis PriceBasis => UsesLowestAsk && Choice is { IsPercentage: false } ? AlertPriceBasis.LowestAsk : AlertPriceBasis.ReferencePrice;

    public static AlertDraft Read(Func<string, string?> value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return new AlertDraft(
            value(ItemParameter),
            value(ChoiceParameter),
            value(ThresholdParameter)?.Trim(),
            value(BasisParameter) == LowestAskValue,
            value(RepeatingParameter) == TrueValue);
    }

    /// <summary>Replaces the choice "at this price" by the direction from the price now.</summary>
    public AlertDraft Towards(AlertItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (ChoiceKey != PriceValue)
        {
            return this;
        }

        var falling = this with { ChoiceKey = AlertChoice.Find(AlertConditionType.PriceBelow, null)!.Key };
        var current = UsesLowestAsk ? item.LowestAsk : item.ReferencePrice;
        return falling.TryReadThreshold(out var threshold) && threshold > current
            ? this with { ChoiceKey = AlertChoice.Find(AlertConditionType.PriceAbove, null)!.Key }
            : falling;
    }

    /// <summary>The draft in the return path of a sign-in link, or null when it leads somewhere else.</summary>
    public static AlertDraft? FromReturnPath(string returnPath)
    {
        ArgumentNullException.ThrowIfNull(returnPath);
        var queryStart = returnPath.IndexOf('?', StringComparison.Ordinal);
        if (queryStart < 0 || returnPath[..queryStart] != AccountPaths.AlertForm)
        {
            return null;
        }

        var query = QueryHelpers.ParseQuery(returnPath[queryStart..]);
        var draft = Read(name => query.TryGetValue(name, out var found) ? found.ToString() : null);
        return draft.Threshold is null ? null : draft;
    }

    public string ToPath() => QueryHelpers.AddQueryString(AccountPaths.AlertForm, new Dictionary<string, string?>
    {
        [ItemParameter] = ItemPath,
        [ChoiceParameter] = ChoiceKey,
        [ThresholdParameter] = Threshold,
        [BasisParameter] = UsesLowestAsk ? LowestAskValue : TypicalValue,
        [RepeatingParameter] = IsRepeating ? TrueValue : null,
    });

    /// <summary>
    /// Reads the threshold: digits with one decimal point or comma, and a currency or percent sign around them. A comma with
    /// three digits after it could be a thousand or a decimal, so it is refused instead of guessed. The same separator twice, as
    /// in 1,250,000, can only separate thousands.
    /// </summary>
    public bool TryReadThreshold(out decimal threshold)
    {
        threshold = 0m;
        var text = (Threshold ?? string.Empty).Trim().Trim('$', '%', ' ');
        if (Choice is not { } choice || text.Length is 0 or > MaximumThresholdLength || text.Any(character => character is not ((>= '0' and <= '9') or '.' or ',')))
        {
            return false;
        }

        var separator = text.LastIndexOfAny(['.', ',']);
        if (separator > 0 && text.IndexOf(text[separator], StringComparison.Ordinal) != separator)
        {
            var thousands = text.Split(text[separator]);
            if (thousands[0].Length is 0 or > 3 || thousands[0].Any(character => !char.IsAsciiDigit(character)) || thousands.Skip(1).Any(group => group.Length != 3 || group.Any(character => !char.IsAsciiDigit(character))))
            {
                return false;
            }

            text = string.Concat(thousands);
        }
        else if (separator >= 0)
        {
            var whole = text[..separator];
            var decimals = text[(separator + 1)..];
            if (decimals.Length is 0 or > MaximumDecimals || whole.Contains(text[separator], StringComparison.Ordinal) || (text[separator] == ',' && decimals.Length == 3))
            {
                return false;
            }

            var groups = whole.Split('.', ',');
            if (groups.Length > 1 && groups.Skip(1).Any(group => group.Length != 3))
            {
                return false;
            }

            text = string.Concat(groups) + "." + decimals;
        }

        var maximum = choice.ConditionType switch
        {
            AlertConditionType.ChangePercentAbove => MaximumRisePercent,
            AlertConditionType.ChangePercentBelow => MaximumFallPercent,
            _ => MaximumPrice,
        };
        return decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out threshold) && threshold > 0m && threshold <= maximum;
    }
}
