using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Net.Http.Headers;
using VirtualEconomyIndex.Api.Composition;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Api.Endpoints.Indexes;

/// <summary>Index values and their daily closes, as JSON and as a file (tasks API-013 and API-014, without keys and hourly values).</summary>
public sealed class IndexEndpointModule : IEndpointModule
{
    private const string UnknownIndex = "There is no such index. GET " + ApiRouteGroups.VersionOnePrefix + "/indexes lists them.";
    private const string ValueFormat = "0.00";

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        if (!endpoints.TryMapVersionOneGroup(out var group))
        {
            return;
        }

        group.MapGet("/indexes", GetIndexesAsync).CacheOutput(QueryCachePolicyNames.Index).WithOpenLicence();
        group.MapGet("/indexes/{indexSlug}", GetIndexAsync).CacheOutput(QueryCachePolicyNames.Index).WithOpenLicence();
        group.MapGet("/indexes/{indexSlug}/values", GetValuesAsync).CacheOutput(QueryCachePolicyNames.Index).WithOpenLicence();
        group.MapGet("/indexes/{indexSlug}/history.csv", GetFileAsync).CacheOutput(QueryCachePolicyNames.Index).WithOpenLicence();
    }

    private static async Task<IResult> GetIndexesAsync(IIndexListQuery query, IIndexPageQuery pageQuery, ApiAnswers answers, CancellationToken cancellationToken)
    {
        // An index whose page is not served yet is left out, as its own address is.
        var indexes = new List<IndexListEntryReadModel>();
        foreach (var index in (await query.GetAsync(cancellationToken)).Indexes)
        {
            if (await ReadAsync(pageQuery, index.Slug, cancellationToken) is not null)
            {
                indexes.Add(index);
            }
        }

        return answers.Ok(indexes
            .Select(index => new ListedIndexAnswer(
                index.Slug,
                index.Name,
                answers.PageAddress(PagePath(index.Slug)),
                index.CurrentValue,
                index.CurrentValueAtUtc,
                index.PreviousCloseValue,
                index.Change24HoursPercent,
                index.Change7DaysPercent,
                index.Change30DaysPercent))
            .ToList());
    }

    private static async Task<IResult> GetIndexAsync(string indexSlug, IIndexPageQuery query, ApiAnswers answers, CancellationToken cancellationToken)
    {
        return await ReadAsync(query, indexSlug, cancellationToken) is not { } page
            ? ApiAnswers.NotFound(UnknownIndex)
            : answers.Ok(new IndexAnswer(
                page.Index.Slug,
                page.Index.Name,
                answers.PageAddress(PagePath(page.Index.Slug)),
                page.MethodologyPath is { } methodologyPath ? answers.PageAddress(methodologyPath) : null,
                page.Index.BaseValue,
                Day(page.Index.BaseDate),
                page.Index.CurrentValue,
                page.Index.CurrentValueAtUtc,
                page.Index.PreviousCloseValue,
                page.Statistics.ConstituentCount));
    }

    private static async Task<IResult> GetValuesAsync(
        string indexSlug,
        string? from,
        string? to,
        IIndexPageQuery pageQuery,
        IIndexValuesQuery valuesQuery,
        ApiAnswers answers,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        if (await ReadAsync(pageQuery, indexSlug, cancellationToken) is not { } page)
        {
            return ApiAnswers.NotFound(UnknownIndex);
        }

        if (!ApiDateRange.TryParse(from, to, page.Index.BaseDate, Yesterday(timeProvider), out var range))
        {
            return ApiAnswers.BadRequest("from and to must be days such as 2026-12-01, and from must not be after to.");
        }

        var closes = await ReadClosesAsync(valuesQuery, page.Index.Identifier, range, cancellationToken);
        return answers.Ok(new IndexValuesAnswer(
            page.Index.Slug,
            answers.PageAddress(PagePath(page.Index.Slug)),
            Day(range.From),
            Day(range.To),
            closes.Select(close => new IndexCloseAnswer(Day(close), close.Value, close.OpenValue, close.HighValue, close.LowValue)).ToList()));
    }

    private static async Task<IResult> GetFileAsync(
        string indexSlug,
        HttpContext context,
        IIndexPageQuery pageQuery,
        IIndexValuesQuery valuesQuery,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        if (await ReadAsync(pageQuery, indexSlug, cancellationToken) is not { } page)
        {
            return ApiAnswers.NotFound(UnknownIndex);
        }

        var closes = await ReadClosesAsync(valuesQuery, page.Index.Identifier, new ApiDateRange(page.Index.BaseDate, Yesterday(timeProvider)), cancellationToken);
        var file = new StringBuilder("date,value,open,high,low\n");
        foreach (var close in closes)
        {
            file.Append(CultureInfo.InvariantCulture, $"{Day(close)},{Number(close.Value)},{Number(close.OpenValue)},{Number(close.HighValue)},{Number(close.LowValue)}\n");
        }

        context.Response.Headers[HeaderNames.ContentDisposition] = $"attachment; filename=\"{page.Index.Slug}-daily-closes.csv\"";
        return Results.Text(file.ToString(), "text/csv", Encoding.UTF8);
    }

    private static async Task<IndexPageReadModel?> ReadAsync(IIndexPageQuery query, string indexSlug, CancellationToken cancellationToken)
    {
        var page = await query.GetAsync(indexSlug, cancellationToken);
        return page is null || page.IndexState == IndexState.Hidden ? null : page;
    }

    private static async Task<IReadOnlyList<IndexValuePointReadModel>> ReadClosesAsync(
        IIndexValuesQuery query,
        short indexIdentifier,
        ApiDateRange range,
        CancellationToken cancellationToken)
    {
        // The days asked for lie outside those of the index, or it starts today and has no close yet.
        if (range.From > range.To)
        {
            return [];
        }

        var values = await query.GetAsync(
            indexIdentifier,
            range.From.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            range.To.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc),
            IndexValueGranularity.Daily,
            cancellationToken);
        return values?.Values.Where(value => value.IsFinal).ToList() ?? [];
    }

    private static DateOnly Yesterday(TimeProvider timeProvider) => DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime).AddDays(-1);

    private static string PagePath(string indexSlug) => $"/indexes/{indexSlug}/";

    private static string Number(decimal? value) => value?.ToString(ValueFormat, CultureInfo.InvariantCulture) ?? string.Empty;

    private static string Day(IndexValuePointReadModel value) => Day(DateOnly.FromDateTime(value.PeriodStartUtc));

    private static string Day(DateOnly day) => day.ToString(ApiDateRange.DateFormat, CultureInfo.InvariantCulture);
}
