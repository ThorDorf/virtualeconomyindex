namespace VirtualEconomyIndex.Web.Components.CurrencySelector;

/// <summary>One currency offered by the selector.</summary>
/// <param name="Code">The ISO 4217 code of three capital letters, for example <c>EUR</c>.</param>
/// <param name="Name">The name shown in the menu, for example <c>Euro</c>.</param>
public sealed record CurrencySelectorEntry(string Code, string Name);
