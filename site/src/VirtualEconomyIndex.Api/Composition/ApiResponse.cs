using System.Text.Json.Serialization;

namespace VirtualEconomyIndex.Api.Composition;

/// <summary>The body of every successful answer (architecture section 6, "Envelope").</summary>
public sealed record ApiResponse<T>(T Data, ApiResponseMeta Meta);

/// <summary>What is said about every answer. The currency is left out of an answer without prices, and the paging members out of one without pages.</summary>
public sealed record ApiResponseMeta(
    DateTime GeneratedAtUtc,
    string Attribution,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? CurrencyCode = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? Page = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? PageSize = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? TotalCount = null);
