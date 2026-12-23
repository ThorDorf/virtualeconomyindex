using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Composition.Jobs;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Features.WarmUp;

/// <summary>
/// Makes the most visited pages again at the end of every <c>/jobs/run</c> call, after new prices removed them from the
/// output cache, so that a visitor does not wait for them. It also does so after the first step since the application
/// started: the first page of every kind takes seconds then, because its code and its queries are still being compiled.
/// Nothing runs on a timer (TECH-4), and a page that is still in the cache costs nothing.
/// </summary>
public sealed partial class WarmUpHandler(
    RequestPipeline requestPipeline,
    IServiceScopeFactory scopeFactory,
    IOptions<WarmUpOptions> options,
    IOptions<SeoOptions> seoOptions,
    ILogger<WarmUpHandler> logger) : IJobStepCompletedHandler
{
    private bool hasRun;

    public async Task OnStepCompletedAsync(JobStepCompletion completion, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(completion);

        if (!options.Value.Enabled || (hasRun && completion.JobName is not null))
        {
            return;
        }

        hasRun = true;
        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(TimeSpan.FromSeconds(options.Value.TimeoutSeconds));
        try
        {
            var origin = new Uri(seoOptions.Value.PublicOrigin);
            foreach (var path in await ReadPathsAsync(timeoutSource.Token))
            {
                timeoutSource.Token.ThrowIfCancellationRequested();
                await requestPipeline.GetAsync(origin, path, timeoutSource.Token);
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            LogTimedOut(logger, options.Value.TimeoutSeconds);
        }
    }

    private async Task<IEnumerable<string>> ReadPathsAsync(CancellationToken cancellationToken)
    {
        if (!options.Value.IncludesGameHubs)
        {
            return options.Value.Paths;
        }

        await using var scope = scopeFactory.CreateAsyncScope();
        var games = await scope.ServiceProvider.GetRequiredService<IGameListQuery>().GetAsync(cancellationToken);
        return options.Value.Paths.Concat(games.Games.Select(game => $"/{game.Slug}/")).Distinct(StringComparer.Ordinal);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Preparing the most visited pages was stopped after {TimeoutSeconds} seconds; the rest waits for the next call.")]
    private static partial void LogTimedOut(ILogger logger, int timeoutSeconds);
}
