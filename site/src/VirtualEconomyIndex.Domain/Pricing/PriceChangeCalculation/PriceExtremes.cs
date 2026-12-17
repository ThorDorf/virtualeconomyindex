namespace VirtualEconomyIndex.Domain.Pricing;

/// <summary>The highest and lowest daily close, and the earliest date in the series.</summary>
/// <param name="High">The maximum close; the earliest date wins a tie.</param>
/// <param name="Low">The minimum close; the earliest date wins a tie.</param>
/// <param name="FirstObservationDate">The earliest date of the series.</param>
public sealed record PriceExtremes(DailyClose High, DailyClose Low, DateOnly FirstObservationDate);
