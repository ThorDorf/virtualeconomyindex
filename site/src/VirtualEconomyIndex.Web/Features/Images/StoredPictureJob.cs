using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Web.Features.Images;

/// <summary>
/// Fetches the pictures of <see cref="ItemImageOptions.StoredPictures"/> that are not kept yet, the most expensive items first, so
/// that hardly any visitor waits for the slow source. What is kept is never fetched again; an interrupted run goes on by itself.
/// </summary>
public sealed class StoredPictureJob(VirtualEconomyIndexDbContext database, StoredPictureStore store, IOptions<ItemImageOptions> options, TimeProvider timeProvider) : IBackgroundJob
{
    private const string Continuing = "fetching";

    public string Name => nameof(StoredPictureJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var waiting = new List<(string Folder, int Identifier, decimal Price)>();
        foreach (var (folder, beginning) in options.Value.StoredPictures)
        {
            var items = await database.Set<Item>()
                .AsNoTracking()
                .Where(item => item.ImageSourceUrl!.StartsWith(beginning))
                .Select(item => new
                {
                    item.ImageSourceUrl,
                    Price = database.Set<ReferencePrice>().Where(price => price.VariantIdentifier == item.DefaultVariantIdentifier).Select(price => price.Price).FirstOrDefault(),
                })
                .ToListAsync(cancellationToken);
            waiting.AddRange(items
                .Select(item => (folder, Identifier: int.Parse(item.ImageSourceUrl.AsSpan(beginning.Length), CultureInfo.InvariantCulture), item.Price ?? 0))
                .Where(item => store.IsWaiting(folder, item.Identifier)));
        }

        int fetched = 0, failed = 0;
        await Parallel.ForEachAsync(
            waiting.OrderByDescending(item => item.Price),
            new ParallelOptions { MaxDegreeOfParallelism = options.Value.StoredPictureJobParallelRequests, CancellationToken = cancellationToken },
            async (item, token) =>
            {
                // One request may last as long as its time limit, and the step has to end in time.
                if (timeProvider.GetUtcNow().UtcDateTime.AddSeconds(options.Value.StoredPictureTimeoutSeconds) >= context.DeadlineUtc)
                {
                    return;
                }

                var (path, _) = await store.GetAsync(item.Folder, item.Identifier, token);
                Interlocked.Increment(ref path is null ? ref failed : ref fetched);
            });

        var remaining = waiting.Count - fetched - failed;
        var summary = string.Create(CultureInfo.InvariantCulture, $"{fetched} pictures fetched, {failed} not, {remaining} left.");

        // Without a single picture the source is down; the next run tries again.
        return remaining > 0 && fetched > 0
            ? JobStepResult.Continue(Continuing, fetched, failed, remaining, summary)
            : JobStepResult.Completed(fetched, failed, summary);
    }
}
