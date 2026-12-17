namespace VirtualEconomyIndex.Domain.Pricing;

/// <summary>A currency code of 3 to 10 upper-case letters or digits, for example <c>USD</c>.</summary>
public readonly record struct CurrencyCode
{
    private const int MinimumLength = 3;
    private const int MaximumLength = 10;

    public CurrencyCode(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        if (value.Length < MinimumLength || value.Length > MaximumLength || !value.All(IsUpperCaseLetterOrDigit))
        {
            throw new ArgumentException(
                $"A currency code is {MinimumLength} to {MaximumLength} upper-case letters or digits, but was '{value}'.",
                nameof(value));
        }

        Value = value;
    }

    public static CurrencyCode UnitedStatesDollar { get; } = new("USD");

    public static CurrencyCode Euro { get; } = new("EUR");

    public string Value { get; }

    public override string ToString() => Value;

    private static bool IsUpperCaseLetterOrDigit(char character) =>
        character is >= 'A' and <= 'Z' or >= '0' and <= '9';
}
