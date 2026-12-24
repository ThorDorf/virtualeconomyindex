namespace VirtualEconomyIndex.Web.Pages.Account;

/// <summary>A price offered with one tap.</summary>
/// <param name="Text">The change from the price now, such as "−10%".</param>
/// <param name="Threshold">The price for the field.</param>
/// <param name="Url">This page with the price filled in.</param>
/// <param name="IsCurrent">True when it is the price in the field.</param>
public sealed record AlertPriceSuggestion(string Text, string Threshold, string Url, bool IsCurrent);
