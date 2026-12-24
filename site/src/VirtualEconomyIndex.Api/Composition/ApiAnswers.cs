using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Api.Composition;

/// <summary>Writes the envelope and the errors, so that every address answers the same way.</summary>
public sealed class ApiAnswers(IOptions<ApiOptions> options, IConfiguration configuration, TimeProvider timeProvider)
{
    /// <summary>The address of the site, which the web project keeps under this key.</summary>
    private const string PublicOriginKey = "Seo:PublicOrigin";

    internal static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new PlainDecimalConverter() } };

    private readonly string publicOrigin = configuration[PublicOriginKey] ?? string.Empty;

    /// <summary>The full address of a page of the site, the one to link to beside its figures.</summary>
    public string PageAddress(string path) => publicOrigin + path;

    /// <summary>An answer whose figures are not all money.</summary>
    public IResult Ok<T>(T data) => Results.Json(new ApiResponse<T>(data, Meta()), Json);

    /// <summary>An answer with prices, which are in United States dollars.</summary>
    public IResult Prices<T>(T data) => Results.Json(new ApiResponse<T>(data, Meta() with { CurrencyCode = CurrencyCode.UnitedStatesDollar.Value }), Json);

    public IResult Page<T>(IReadOnlyList<T> items, int page, int pageSize, int totalCount) =>
        Results.Json(new ApiResponse<IReadOnlyList<T>>(items, Meta() with { CurrencyCode = CurrencyCode.UnitedStatesDollar.Value, Page = page, PageSize = pageSize, TotalCount = totalCount }), Json);

    public static IResult NotFound(string detail) => Results.Problem(detail, statusCode: StatusCodes.Status404NotFound);

    public static IResult BadRequest(string detail) => Results.Problem(detail, statusCode: StatusCodes.Status400BadRequest);

    public static IResult Unavailable() => Results.Problem("The figures cannot be read right now. Try again in a few minutes.", statusCode: StatusCodes.Status503ServiceUnavailable);

    /// <summary>What stands beside the prices of a file that is made in advance.</summary>
    internal ApiResponseMeta FileMeta(int totalCount) => Meta() with { CurrencyCode = CurrencyCode.UnitedStatesDollar.Value, TotalCount = totalCount };

    private ApiResponseMeta Meta() => new(timeProvider.GetUtcNow().UtcDateTime, options.Value.AttributionText);
}
