using System.Reflection.Metadata;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.Extensions.Caching.Hybrid;
using VirtualEconomyIndex.Web.Hosting.Development;

[assembly: MetadataUpdateHandler(typeof(ChangedCodeCacheEviction))]

namespace VirtualEconomyIndex.Web.Hosting.Development;

/// <summary>Development only: .NET calls <see cref="ClearCache"/> when changed code was applied to the running site.</summary>
internal sealed class ChangedCodeCacheEviction(HybridCache hybridCache) : IHostedService
{
    private const string EveryEntry = "*";

    private static HybridCache? cache;

    /// <summary>Markup changes no answer from the database, so the slow queries are kept for it.</summary>
    public static void ClearCache(Type[]? updatedTypes)
    {
        if (updatedTypes is null || updatedTypes.Any(type => !IsMarkup(type)))
        {
            cache?.RemoveByTagAsync(EveryEntry).AsTask().GetAwaiter().GetResult();
        }
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        cache = hybridCache;
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        cache = null;
        return Task.CompletedTask;
    }

    private static bool IsMarkup(Type type) =>
        type.IsSubclassOf(typeof(RazorPageBase)) || (type.DeclaringType is { } outerType && IsMarkup(outerType));
}
