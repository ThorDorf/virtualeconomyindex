namespace VirtualEconomyIndex.Worker.Jobs.PriceDayRecoveryJob;

/// <summary>What <see cref="PriceDayRecoveryJob"/> saves between its steps.</summary>
/// <param name="Day">The day that is being recovered.</param>
/// <param name="NextVariant">The first variant of the day that is not yet done, or null when only its daily closes are left to write.</param>
/// <param name="WrittenCount">Prices written so far.</param>
public sealed record PriceDayRecoveryJobState(DateOnly Day, int? NextVariant, int WrittenCount);
