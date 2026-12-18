using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace VirtualEconomyIndex.Web.Components.CurrencySelector;

/// <summary>The <c>CurrencySelector</c> configuration section, with its defaults in <c>Configuration/Web.CurrencySelector.json</c>.</summary>
public sealed partial class CurrencySelectorOptions : IValidatableObject
{
    public const string SectionName = "CurrencySelector";

    /// <summary>The code of the currency the server writes into every page (decision URL-3); it is always first in <see cref="CurrencyCodes"/>.</summary>
    public const string BaseCurrencyCode = "USD";

    /// <summary>The codes offered in the menu, in menu order: <c>USD</c> first, each three capital letters, none twice.</summary>
    public List<string> CurrencyCodes { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var name = SectionName + ":" + nameof(CurrencyCodes);
        if (CurrencyCodes is not { Count: > 0 })
        {
            yield return new ValidationResult(name + " must list at least " + BaseCurrencyCode + ".", [nameof(CurrencyCodes)]);
            yield break;
        }

        if (!string.Equals(CurrencyCodes[0], BaseCurrencyCode, StringComparison.Ordinal))
        {
            yield return new ValidationResult(name + " must start with " + BaseCurrencyCode + ".", [nameof(CurrencyCodes)]);
        }

        foreach (var code in CurrencyCodes.Where(code => code is null || !CodePattern().IsMatch(code)))
        {
            yield return new ValidationResult(
                name + " holds \"" + code + "\", which is not three capital letters.",
                [nameof(CurrencyCodes)]);
        }

        foreach (var code in CurrencyCodes.Where(code => code is not null).GroupBy(code => code, StringComparer.Ordinal).Where(group => group.Count() > 1))
        {
            yield return new ValidationResult(name + " lists " + code.Key + " more than once.", [nameof(CurrencyCodes)]);
        }
    }

    [GeneratedRegex("^[A-Z]{3}$")]
    private static partial Regex CodePattern();
}
