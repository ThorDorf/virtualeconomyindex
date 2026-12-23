using System.Globalization;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.AccountServices.AlertItems;
using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Web.Features.Accounts.Alerts;

/// <summary>Writes an alert in words, the same on the pages and in the email that confirms it.</summary>
public sealed class AlertText(IStringLocalizer<AlertText> text, IPriceTextFormatter formatter)
{
    /// <summary>The words of a choice in the form, such as "the price falls to".</summary>
    public string Choice(AlertChoice choice)
    {
        ArgumentNullException.ThrowIfNull(choice);
        return text["Choice." + choice.Key].Value;
    }

    /// <summary>The condition with its value, such as "Falls to $25.00".</summary>
    public string Condition(AlertChoice choice, decimal threshold, AlertPriceBasis priceBasis, string currencyCode)
    {
        ArgumentNullException.ThrowIfNull(choice);
        var value = choice.IsPercentage ? threshold.ToString("0.##", CultureInfo.InvariantCulture) + "%" : formatter.FormatPrice(threshold, currencyCode);
        return text[(priceBasis == AlertPriceBasis.LowestAsk ? "ConditionLowest." : "Condition.") + choice.Key, value].Value;
    }

    /// <summary>The condition of a stored alert.</summary>
    public string Condition(Alert alert, AlertItem? item)
    {
        ArgumentNullException.ThrowIfNull(alert);
        return AlertChoice.Find(alert.ConditionType, alert.WindowKey) is { } choice
            ? Condition(choice, alert.ThresholdValue ?? 0m, alert.PriceBasis, item?.CurrencyCode ?? CurrencyCode.UnitedStatesDollar.Value)
            : string.Empty;
    }

    /// <summary>The item and the condition in one line for the email, or null when the draft is not complete.</summary>
    public string? Summary(AlertDraft draft, AlertItem item)
    {
        ArgumentNullException.ThrowIfNull(draft);
        ArgumentNullException.ThrowIfNull(item);
        return draft.Choice is { } choice && draft.TryReadThreshold(out var threshold)
            ? text["Summary", item.DisplayName, Condition(choice, threshold, draft.PriceBasis, item.CurrencyCode)].Value
            : null;
    }

    public string Price(AlertItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return item.ReferencePrice is { } price ? formatter.FormatPrice(price, item.CurrencyCode) : string.Empty;
    }
}
