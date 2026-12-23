using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Worker.Distribution.Core;

/// <summary>The pictures between planning and sending, as files under <c>Distribution:ImageDirectory</c>.</summary>
public sealed class DistributionImageStore(IOptions<DistributionOptions> options, IHostEnvironment environment, TimeProvider timeProvider)
{
    private const string Extension = ".png";

    private string Root => Path.GetFullPath(options.Value.ImageDirectory, environment.ContentRootPath);

    /// <summary>Writes the picture and returns its file name.</summary>
    public async Task<string> WriteAsync(string key, byte[] content, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);
        Directory.CreateDirectory(Root);
        var fileName = string.Concat(key.Select(character => char.IsAsciiLetterOrDigit(character) ? char.ToLowerInvariant(character) : '-')) + Extension;
        await File.WriteAllBytesAsync(Path.Combine(Root, fileName), content, cancellationToken).ConfigureAwait(false);
        return fileName;
    }

    /// <summary>The picture, or null when the file is gone.</summary>
    public async Task<byte[]?> ReadAsync(string? fileName, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(fileName))
        {
            return null;
        }

        var path = Path.Combine(Root, Path.GetFileName(fileName));
        return File.Exists(path) ? await File.ReadAllBytesAsync(path, cancellationToken).ConfigureAwait(false) : null;
    }

    public void DeleteOld()
    {
        if (!Directory.Exists(Root))
        {
            return;
        }

        var oldest = timeProvider.GetUtcNow().UtcDateTime.AddDays(-options.Value.Limits.ImageRetentionDays);
        foreach (var path in Directory.EnumerateFiles(Root, "*" + Extension).Where(path => File.GetLastWriteTimeUtc(path) < oldest))
        {
            File.Delete(path);
        }
    }
}
