using Microsoft.AspNetCore.OutputCaching;

namespace VirtualEconomyIndex.Data.Tests.Composition.CacheInvalidation;

/// <summary>An output cache store that records every tag it was asked to evict.</summary>
internal sealed class RecordingOutputCacheStore : IOutputCacheStore
{
    public List<string> EvictedTags { get; } = [];

    public ValueTask EvictByTagAsync(string tag, CancellationToken cancellationToken)
    {
        EvictedTags.Add(tag);
        return ValueTask.CompletedTask;
    }

    public ValueTask<byte[]?> GetAsync(string key, CancellationToken cancellationToken) => ValueTask.FromResult<byte[]?>(null);

    public ValueTask SetAsync(string key, byte[] value, string[]? tags, TimeSpan validFor, CancellationToken cancellationToken) =>
        ValueTask.CompletedTask;
}
