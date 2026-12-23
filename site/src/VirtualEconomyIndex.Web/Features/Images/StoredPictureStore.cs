using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Features.Images;

/// <summary>Fetches each picture of <see cref="ItemImageOptions.StoredPictures"/> once and keeps it as a file.</summary>
public sealed partial class StoredPictureStore(
    IOptions<ItemImageOptions> options,
    IHttpClientFactory httpClientFactory,
    IWebHostEnvironment environment,
    TimeProvider timeProvider,
    ILogger<StoredPictureStore> logger) : IDisposable
{
    public const string HttpClientName = "StoredPictures";

    private const int MaximumBytes = 100_000;
    private static readonly TimeSpan MissingFor = TimeSpan.FromHours(6);

    private readonly SemaphoreSlim requests = new(options.Value.StoredPictureParallelRequests);
    private readonly ConcurrentDictionary<string, DateTimeOffset> missing = new(StringComparer.Ordinal);

    /// <summary>Whether the picture is neither kept nor known to be missing at the source.</summary>
    public bool IsWaiting(string folder, int identifier)
    {
        var name = NameOf(folder, identifier);
        return !File.Exists(PathOf(name)) && !IsKnownMissing(name);
    }

    /// <summary>The file with the picture; null in <c>FilePath</c> when the source has none or did not answer in time.</summary>
    public async Task<(string? FilePath, bool IsMissing)> GetAsync(string folder, int identifier, CancellationToken cancellationToken)
    {
        var name = NameOf(folder, identifier);
        var path = PathOf(name);
        if (File.Exists(path))
        {
            return (path, false);
        }

        if (IsKnownMissing(name))
        {
            return (null, true);
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(options.Value.StoredPictureTimeoutSeconds));
        try
        {
            await requests.WaitAsync(timeout.Token);
            try
            {
                if (File.Exists(path))
                {
                    return (path, false);
                }

                return await FetchAsync(options.Value.StoredPictures[folder] + identifier.ToString(CultureInfo.InvariantCulture), path, timeout.Token)
                    ? (path, false)
                    : Missing(name);
            }
            finally
            {
                requests.Release();
            }
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException or UnauthorizedAccessException
            || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            LogNotFetched(exception, name);
            return (null, false);
        }
    }

    public void Dispose() => requests.Dispose();

    private static string NameOf(string folder, int identifier) => string.Create(CultureInfo.InvariantCulture, $"{folder}/{identifier}.gif");

    private string PathOf(string name) => Path.Combine(environment.ContentRootPath, options.Value.StoredPicturesDirectory, name);

    private bool IsKnownMissing(string name) => missing.TryGetValue(name, out var until) && until > timeProvider.GetUtcNow();

    private (string? FilePath, bool IsMissing) Missing(string name)
    {
        missing[name] = timeProvider.GetUtcNow() + MissingFor;
        return (null, true);
    }

    /// <summary>Returns false when the source has no picture of the item.</summary>
    private async Task<bool> FetchAsync(string address, string path, CancellationToken cancellationToken)
    {
        using var client = httpClientFactory.CreateClient(HttpClientName);
        client.MaxResponseContentBufferSize = MaximumBytes;
        using var response = await client.GetAsync(new Uri(address), cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return false;
        }

        response.EnsureSuccessStatusCode();
        var picture = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        if (!picture.AsSpan().StartsWith("GIF8"u8))
        {
            return false;
        }

        // Written beside its place and then moved, so nobody reads half a picture.
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporaryPath = path + "." + Path.GetRandomFileName();
        await File.WriteAllBytesAsync(temporaryPath, picture, cancellationToken);
        File.Move(temporaryPath, path, overwrite: true);
        return true;
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Warning, Message = "The picture {Name} could not be fetched; the visitor gets the address of the source.")]
    private partial void LogNotFetched(Exception exception, string name);
}
