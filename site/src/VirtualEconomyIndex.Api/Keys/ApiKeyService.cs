using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Accounts;

namespace VirtualEconomyIndex.Api.Keys;

internal sealed class ApiKeyService(
    VirtualEconomyIndexDbContext context,
    ApiKeyDirectory directory,
    ApiUsageCounters counters,
    IMemoryCache memoryCache,
    IOptions<ApiKeyOptions> options,
    TimeProvider timeProvider) : IApiKeyService
{
    public async Task<ApiKeyOverview?> FindAsync(long userIdentifier, CancellationToken cancellationToken)
    {
        var key = await context.Set<ApiKey>().AsNoTracking()
            .Where(key => key.UserIdentifier == userIdentifier && key.RevokedAtUtc == null)
            .OrderByDescending(key => key.Identifier)
            .Select(key => new { key.Identifier, key.Name, key.KeyPrefix, key.CreatedAtUtc })
            .FirstOrDefaultAsync(cancellationToken);
        return key is null
            ? null
            : new ApiKeyOverview(
                key.Name,
                key.KeyPrefix,
                DateTime.SpecifyKind(key.CreatedAtUtc, DateTimeKind.Utc),
                await counters.UsedTodayAsync(key.Identifier, cancellationToken),
                memoryCache.Get<string>(NewKeyEntry(key.Identifier)));
    }

    public async Task<string> CreateAsync(long userIdentifier, string name, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(name);
        var text = ApiKeyText.Create();
        var key = new ApiKey
        {
            CreatedAtUtc = timeProvider.GetUtcNow().UtcDateTime,
            UserIdentifier = userIdentifier,
            Name = name,
            KeyPrefix = text[..ApiKeyText.VisibleLength],
            KeyHash = ApiKeyText.Hash(text),
            TierName = ApiKeyOptions.TierName,
        };
        await using (var transaction = await context.Database.BeginTransactionAsync(cancellationToken))
        {
            await RevokeRowsAsync(userIdentifier, cancellationToken);
            context.Add(key);
            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        directory.Forget();
        memoryCache.Set(NewKeyEntry(key.Identifier), text, new MemoryCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(options.Value.NewKeyVisibleMinutes), Size = 1 });
        return text;
    }

    public async Task RevokeAsync(long userIdentifier, CancellationToken cancellationToken)
    {
        await RevokeRowsAsync(userIdentifier, cancellationToken);
        directory.Forget();
    }

    private static string NewKeyEntry(long identifier) => $"new-api-key:{identifier}";

    /// <summary>The rows stay for their counts and go with the account.</summary>
    private Task<int> RevokeRowsAsync(long userIdentifier, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        return context.Set<ApiKey>()
            .Where(key => key.UserIdentifier == userIdentifier && key.RevokedAtUtc == null)
            .ExecuteUpdateAsync(update => update.SetProperty(key => key.RevokedAtUtc, now), cancellationToken);
    }
}
