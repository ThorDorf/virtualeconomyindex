using System.Data.Common;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.Content.Documents;

namespace VirtualEconomyIndex.Web.Components.Navigation;

/// <summary>
/// Asks <see cref="IContentDocumentService"/> from a new scope whether a document is served at a path, and remembers the
/// answer for <see cref="NavigationOptions.CacheSeconds"/>, like the merged navigation entries.
/// </summary>
public sealed partial class NavigationTargetAvailability(
    IServiceScopeFactory scopeFactory,
    IMemoryCache memoryCache,
    IOptions<NavigationOptions> options,
    ILogger<NavigationTargetAvailability> logger) : INavigationTargetAvailability
{
    internal const string CacheKeyPrefix = "VirtualEconomyIndex.Navigation.ContentAvailable:";

    public async ValueTask<bool> IsContentAvailableAsync(string path, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);

        var cacheKey = CacheKeyPrefix + path;
        if (memoryCache.TryGetValue(cacheKey, out bool cached))
        {
            return cached;
        }

        bool available;
        try
        {
            using var scope = scopeFactory.CreateScope();
            var documentService = scope.ServiceProvider.GetRequiredService<IContentDocumentService>();
            available = await documentService.GetByUrlPathAsync(path, cancellationToken).ConfigureAwait(false) is not null;
        }
        catch (DbException exception)
        {
            LogLookupFailed(logger, path, exception.Message);
            return false;
        }

        memoryCache.Set(cacheKey, available, TimeSpan.FromSeconds(options.Value.CacheSeconds));
        return available;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Whether a content document is served at \"{Path}\" could not be read, so its links are hidden: {Reason}")]
    private static partial void LogLookupFailed(ILogger logger, string path, string reason);
}
