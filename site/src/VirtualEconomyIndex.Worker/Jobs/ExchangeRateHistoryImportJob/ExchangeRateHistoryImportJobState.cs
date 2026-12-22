using System.Globalization;

namespace VirtualEconomyIndex.Worker.Jobs.ExchangeRateHistoryImportJob;

/// <summary>
/// The position of a full-history run: the last rate date whose rows are written. The history file is read in ascending
/// date order, so the next step continues with the dates after it. A run without saved state starts at the first date.
/// </summary>
internal sealed record ExchangeRateHistoryImportJobState(DateOnly LastWrittenDate)
{
    private const string DateFormat = "yyyy-MM-dd";

    public string Serialise() => LastWrittenDate.ToString(DateFormat, CultureInfo.InvariantCulture);

    /// <summary>Reads saved state; null for no state. Unreadable state is an error, not a silent restart.</summary>
    public static ExchangeRateHistoryImportJobState? Parse(string? savedState)
    {
        if (string.IsNullOrWhiteSpace(savedState))
        {
            return null;
        }

        if (!DateOnly.TryParseExact(savedState, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            throw new InvalidOperationException("The saved state of ExchangeRateHistoryImportJob is not a date in the form yyyy-MM-dd.");
        }

        return new ExchangeRateHistoryImportJobState(date);
    }
}
