using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.ItemObjectJob;

/// <summary>
/// Gives every item without a picture one of our own drawings (decision TECH-15), so that the games whose pictures we may not
/// show look as alive as the others. A real picture is never replaced. Only differences are written, so a run without news
/// writes nothing and an interrupted one goes on where it stopped.
/// </summary>
public sealed class ItemObjectJob(VirtualEconomyIndexDbContext database, IOptions<ItemObjectJobOptions> options, TimeProvider timeProvider) : IBackgroundJob
{
    public string Name => nameof(ItemObjectJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var settings = options.Value;
        var slugs = settings.Games.Keys.ToList();
        var items = await database.Set<Item>()
            .AsNoTracking()
            .Where(item => slugs.Contains(item.Game!.Slug) && (item.ImageSourceUrl == null || item.ImageSourceUrl.StartsWith(ItemDrawing.Prefix)))
            .Select(item => new { item.Identifier, item.Name, GameSlug = item.Game!.Slug, CategorySlug = item.Category!.Slug, item.ImageSourceUrl })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var chooser = new ItemObjectChooser(settings);
        var changes = items
            .Select(item => (item.Identifier, item.ImageSourceUrl, Key: chooser.Choose(settings.Games[item.GameSlug], item.CategorySlug, item.Name)))
            .Where(item => item.ImageSourceUrl != item.Key)
            .GroupBy(item => item.Key, item => item.Identifier)
            .SelectMany(group => group.Chunk(settings.WriteBatchSize).Select(identifiers => (group.Key, Identifiers: identifiers.ToList())))
            .ToList();

        var written = 0;
        foreach (var (key, identifiers) in changes)
        {
            if (written > 0 && timeProvider.GetUtcNow().UtcDateTime >= context.DeadlineUtc)
            {
                return JobStepResult.Continue(string.Empty, written, 0, null, Summary(written));
            }

            written += await database.Set<Item>()
                .Where(item => identifiers.Contains(item.Identifier))
                .ExecuteUpdateAsync(update => update.SetProperty(item => item.ImageSourceUrl, key), cancellationToken)
                .ConfigureAwait(false);
        }

        return JobStepResult.Completed(written, 0, Summary(written));
    }

    private static string Summary(int written) => string.Create(CultureInfo.InvariantCulture, $"{written} items got another drawing.");
}
