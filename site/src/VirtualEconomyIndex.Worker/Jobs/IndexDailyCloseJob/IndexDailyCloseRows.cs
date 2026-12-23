namespace VirtualEconomyIndex.Worker.Jobs.IndexDailyCloseJob;

/// <summary>One <c>indexes</c> row the job considers: every <c>Live</c> index and every <c>Draft</c> index.</summary>
public sealed record CloseIndexRow(
    short Identifier,
    string Slug,
    string ConfigurationKey,
    string Status,
    decimal Divisor,
    decimal BaseValue,
    DateOnly BaseDate,
    int CurrentConstituentCount,
    bool IsInGameExchange);

/// <summary>One current constituent with its newest daily close on or before the closed day (null when it never had one)
/// and the two closes before that one.</summary>
public sealed record ConstituentCloseRow(
    int VariantIdentifier,
    DateOnly EffectiveFromDate,
    decimal Units,
    decimal Weight,
    short Position,
    decimal? LatestClosePrice,
    DateOnly? LatestCloseDate,
    decimal? PreviousClosePrice = null,
    decimal? CloseBeforePrevious = null);

/// <summary>The stored <c>Daily</c> row of a day.</summary>
public sealed record StoredDailyClose(decimal Value, bool IsFinal);

/// <summary>A stored provisional <c>Daily</c> row of an earlier day.</summary>
public sealed record ProvisionalDailyClose(DateOnly Day, decimal Value, decimal CoveragePercent);

/// <summary>The <c>Daily</c> row to upsert.</summary>
public sealed record DailyCloseRow(
    short IndexIdentifier,
    DateTime PeriodStartUtc,
    decimal Value,
    decimal OpenValue,
    decimal HighValue,
    decimal LowValue,
    decimal CoveragePercent,
    short ConstituentCount,
    bool IsFinal);

/// <summary>A constituent row to insert or update.</summary>
public sealed record ConstituentWrite(int VariantIdentifier, DateOnly EffectiveFromDate, decimal Units, decimal Weight, short Position);

/// <summary>The outcome of one index, for the log and the summary.</summary>
public sealed record IndexCloseResult(string Slug, string Outcome, decimal? Close, decimal? ChangePercent, bool? GatePassed);
