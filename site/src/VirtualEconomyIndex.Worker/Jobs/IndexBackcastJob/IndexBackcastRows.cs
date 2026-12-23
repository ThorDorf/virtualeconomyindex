namespace VirtualEconomyIndex.Worker.Jobs.IndexBackcastJob;

/// <summary>One <c>Live</c> index with the day of its first <c>Daily</c> value (null when it has none).</summary>
public sealed record BackcastIndex(short Identifier, string Slug, decimal Divisor, decimal BaseValue, DateOnly? FirstDailyDay);

/// <summary>One constituent of the first set of an index.</summary>
public sealed record FirstConstituent(int VariantIdentifier, DateOnly EffectiveFromDate, bool IsCurrent, decimal Units, decimal Weight);

/// <summary>One daily close of a variant.</summary>
public sealed record VariantClose(int VariantIdentifier, DateOnly PriceDate, decimal ClosePrice);

/// <summary>One <c>Daily</c> value to insert.</summary>
public sealed record BackcastIndexValue(DateOnly Day, decimal Value, decimal CoveragePercent, short ConstituentCount);
