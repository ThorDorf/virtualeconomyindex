using VirtualEconomyIndex.Domain.Distribution;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Seeding;

/// <summary>Builds the operational sample rows: crawler statistics, job runs, connector health, distribution posts and the indexation check.</summary>
internal static class SiteSampleOperations
{
    public const int CrawlerDayCount = 7;

    public const string SampleHostName = "sample-host";

    private static readonly string[] CrawlerNames = ["Googlebot", "Bingbot"];

    private static readonly short[] StatusCodes = [200, 404];

    /// <summary>Seven days ending yesterday, for each crawler the status 200 and 404 on item pages. Counts follow the day number, so no random draw is made.</summary>
    public static List<CrawlerHitsDaily> CreateCrawlerHits(DateOnly today)
    {
        var rows = new List<CrawlerHitsDaily>();
        for (var dayNumber = 1; dayNumber <= CrawlerDayCount; dayNumber++)
        {
            foreach (var crawlerName in CrawlerNames)
            {
                var isGoogle = crawlerName == "Googlebot";
                foreach (var statusCode in StatusCodes)
                {
                    var requestCount = (isGoogle ? 120 : 40, statusCode) switch
                    {
                        (var baseCount, 200) => baseCount + ((CrawlerDayCount - dayNumber) * 5),
                        (var baseCount, _) => (baseCount / 40) + (dayNumber % 3),
                    };
                    rows.Add(new CrawlerHitsDaily
                    {
                        HitDate = today.AddDays(-dayNumber),
                        CrawlerName = crawlerName,
                        PageType = nameof(PageType.Item),
                        StatusCode = statusCode,
                        RequestCount = requestCount,
                        MedianResponseMilliseconds = statusCode == 200 ? 180 : 60,
                        Percentile95ResponseMilliseconds = statusCode == 200 ? 420 : 140,
                        ResponseBytes = requestCount * (statusCode == 200 ? 48_000L : 3_200L),
                    });
                }
            }
        }

        return rows;
    }

    public static List<JobRun> CreateJobRuns(DateTime nowUtc) =>
    [
        new JobRun
        {
            CreatedAtUtc = nowUtc,
            JobName = "CatalogueImportJob",
            StartedAtUtc = nowUtc.AddHours(-6),
            FinishedAtUtc = nowUtc.AddHours(-6).AddMinutes(4),
            Status = JobRunStatus.Succeeded,
            ProcessedCount = 40,
            FailedCount = 0,
            Summary = "Sample: imported 40 items.",
            HostName = SampleHostName,
        },
        new JobRun
        {
            CreatedAtUtc = nowUtc,
            JobName = "ReferencePriceJob",
            StartedAtUtc = nowUtc.AddMinutes(-10),
            FinishedAtUtc = nowUtc.AddMinutes(-9),
            Status = JobRunStatus.Succeeded,
            ProcessedCount = 160,
            FailedCount = 0,
            Summary = "Sample: recomputed 160 reference prices.",
            HostName = SampleHostName,
        },
    ];

    public static List<ConnectorHealth> CreateConnectorHealth(IEnumerable<Marketplace> marketplaces, DateTime nowUtc) =>
        marketplaces
            .OrderBy(marketplace => marketplace.Identifier)
            .Select(marketplace => new ConnectorHealth
            {
                ConnectorName = marketplace.ConnectorName,
                LastAttemptAtUtc = nowUtc.AddMinutes(-5),
                LastSuccessAtUtc = nowUtc.AddMinutes(-5),
                LastStatusCode = 200,
                ConsecutiveFailureCount = 0,
                LastFetchedCount = 200,
                LastMatchedCount = 196,
                LastUnmatchedCount = 4,
                LastChangedCount = 38,
                LastRejectedCount = 0,
                CircuitState = CircuitState.Closed,
            })
            .ToList();

    /// <summary>One <c>Sent</c> post, one <c>Held</c> post waiting for approval and one <c>Failed</c> post.</summary>
    public static List<DistributionPost> CreateDistributionPosts(DateTime nowUtc, string indexSlug, int indexIdentifier, string itemSlug, int itemIdentifier)
    {
        var yesterdayEvening = nowUtc.Date.AddDays(-1).AddHours(22);
        return
        [
            new DistributionPost
            {
                CreatedAtUtc = nowUtc,
                PostType = "DailyIndexClose",
                ChannelName = "Bluesky",
                Text = "Sample: the VEI CS2 100 closed at 1,038.11.",
                AlternativeText = "Sample line chart of the VEI CS2 100 index.",
                TargetUrl = $"https://virtualeconomyindex.com/indexes/{indexSlug}/",
                RelatedEntityType = "Index",
                RelatedEntityIdentifier = indexIdentifier,
                ScheduledAtUtc = yesterdayEvening,
                State = DistributionPostState.Sent,
                ApprovalState = DistributionApprovalState.NotRequired,
                ExternalPostIdentifier = "sample-post-1",
                AttemptCount = 1,
                SentAtUtc = yesterdayEvening.AddMinutes(1),
                DeduplicationKey = "DailyIndexClose:Bluesky:2026-12-31",
            },
            new DistributionPost
            {
                CreatedAtUtc = nowUtc,
                PostType = "AllTimeExtreme",
                ChannelName = "X",
                Text = "Sample: the AK-47 | Inheritance reached a new all-time high.",
                TargetUrl = $"https://virtualeconomyindex.com/cs2/items/{itemSlug}/",
                RelatedEntityType = "Item",
                RelatedEntityIdentifier = itemIdentifier,
                ScheduledAtUtc = nowUtc.AddHours(1),
                State = DistributionPostState.Held,
                ApprovalState = DistributionApprovalState.Pending,
                HoldReason = "Sample: waiting for the owner's approval.",
                AttemptCount = 0,
                DeduplicationKey = "AllTimeExtreme:X:2027-01-01",
            },
            new DistributionPost
            {
                CreatedAtUtc = nowUtc,
                PostType = "TopMovers",
                ChannelName = "Telegram",
                Text = "Sample: the biggest movers of the last 24 hours.",
                ScheduledAtUtc = nowUtc.AddHours(-3),
                State = DistributionPostState.Failed,
                ApprovalState = DistributionApprovalState.NotRequired,
                AttemptCount = 3,
                LastError = "Sample: the channel answered with status 429.",
                DeduplicationKey = "TopMovers:Telegram:2027-01-01",
            },
        ];
    }

    public static IndexationCheck CreateIndexationCheck(DateOnly today, short cohortIdentifier, int submittedPageCount)
    {
        var monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
        var indexedPageCount = submittedPageCount * 6 / 10;
        return new IndexationCheck
        {
            CohortIdentifier = cohortIdentifier,
            CheckDate = monday,
            SourceName = IndexationCheckSourceName.UrlInspection,
            SubmittedPageCount = submittedPageCount,
            IndexedPageCount = indexedPageCount,
            CrawledNotIndexedPageCount = submittedPageCount / 5,
            DiscoveredNotIndexedPageCount = submittedPageCount - indexedPageCount - (submittedPageCount / 5),
            IndexedShare = 0.6000m,
            CrawledNotIndexedShare = 0.2000m,
            CohortAgeDays = today.DayNumber - today.AddDays(-14).DayNumber,
            CrawlerErrorShare = 0.0000m,
            MedianCrawlerResponseMilliseconds = 180,
            PassesLinkGraphCheck = true,
            PassesAllChecks = false,
            Decision = IndexationCheckDecision.Hold,
            Note = "Sample: the indexed share is below the threshold for the next cohort.",
        };
    }
}
