#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Operations;
#pragma warning restore IDE0130

public sealed record IndexationDashboardCrawlerHitReadModel(
    string CrawlerName,
    short StatusCode,
    int RequestCountLast7Days,
    int RequestCountLast30Days);
