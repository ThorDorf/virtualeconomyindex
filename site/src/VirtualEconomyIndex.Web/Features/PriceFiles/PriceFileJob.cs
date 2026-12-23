using System.Globalization;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Api.Composition;
using VirtualEconomyIndex.Api.Endpoints.PriceFiles;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Web.Features.PriceFiles;

/// <summary>Makes the file with every current price of each game of the data interface, one game after the other.</summary>
public sealed class PriceFileJob(
    IPublicPriceQuery query,
    PriceFileStore store,
    IOptions<ApiOptions> apiOptions,
    IOptions<PriceFileOptions> options,
    TimeProvider timeProvider) : IBackgroundJob
{
    public string Name => nameof(PriceFileJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var games = apiOptions.Value.GameSlugs;
        var next = context.SavedState is { } saved ? int.Parse(saved, CultureInfo.InvariantCulture) : 0;
        var results = new List<string>();
        for (; next < games.Count; next++)
        {
            if (results.Count > 0 && timeProvider.GetUtcNow().UtcDateTime >= context.DeadlineUtc)
            {
                return JobStepResult.Continue(next.ToString(CultureInfo.InvariantCulture), results.Count, 0, games.Count - next, string.Join(" ", results));
            }

            var count = await store.WriteAsync(games[next], ReadAsync(games[next], cancellationToken), cancellationToken);
            results.Add(string.Create(CultureInfo.InvariantCulture, $"{games[next]}: {count} prices."));
        }

        return JobStepResult.Completed(results.Count, 0, string.Join(" ", results));
    }

    private async IAsyncEnumerable<IReadOnlyList<NamedPriceReadModel>> ReadAsync(string gameSlug, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var size = options.Value.PricesPerStatement;
        var last = 0;
        IReadOnlyList<NamedPriceReadModel> part;
        do
        {
            part = await query.GetNamedPricesAsync(gameSlug, last, size, apiOptions.Value.MinimumMarketplaces, cancellationToken);
            if (part.Count > 0)
            {
                last = part[^1].VariantIdentifier;
                yield return part;
            }
        }
        while (part.Count == size);
    }
}
