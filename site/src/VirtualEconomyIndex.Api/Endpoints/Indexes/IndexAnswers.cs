namespace VirtualEconomyIndex.Api.Endpoints.Indexes;

public sealed record ListedIndexAnswer(
    string Slug,
    string Name,
    string PageAddress,
    decimal? CurrentValue,
    DateTime? CurrentValueAtUtc,
    decimal? PreviousClose,
    decimal? ChangePercent24Hours,
    decimal? ChangePercent7Days,
    decimal? ChangePercent30Days);

public sealed record IndexAnswer(
    string Slug,
    string Name,
    string PageAddress,
    string? MethodologyAddress,
    decimal BaseValue,
    string BaseDate,
    decimal? CurrentValue,
    DateTime? CurrentValueAtUtc,
    decimal? PreviousClose,
    int ConstituentCount);

public sealed record IndexValuesAnswer(string IndexSlug, string PageAddress, string From, string To, IReadOnlyList<IndexCloseAnswer> Closes);

public sealed record IndexCloseAnswer(string Date, decimal Close, decimal? Open, decimal? High, decimal? Low);
