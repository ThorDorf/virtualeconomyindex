using System.Text.Json;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Features.Analytics.MorningEmail;

/// <summary>Keeps the one address the morning email goes to, in App_Data, which the web server never hands out.</summary>
public sealed class MorningEmailAddressStore(IHostEnvironment environment, IOptions<MorningEmailOptions> options) : IDisposable
{
    /// <summary>One at a time: the file cannot be read while it is written.</summary>
    private readonly SemaphoreSlim gate = new(1, 1);

    private sealed record Stored(string Address);

    private string FilePath => Path.Combine(environment.ContentRootPath, options.Value.AddressFile);

    /// <summary>The address, or null when there is none and so no email.</summary>
    public async Task<string?> ReadAsync(CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            return File.Exists(FilePath)
                ? JsonSerializer.Deserialize<Stored>(await File.ReadAllTextAsync(FilePath, cancellationToken))?.Address
                : null;
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>Keeps <paramref name="address"/>; null ends the emails.</summary>
    public async Task WriteAsync(string? address, CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            if (address is null)
            {
                File.Delete(FilePath);
                return;
            }

            // Written to the end also when the browser has gone, so that the file is never cut off.
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            await File.WriteAllTextAsync(FilePath, JsonSerializer.Serialize(new Stored(address)), CancellationToken.None);
        }
        finally
        {
            gate.Release();
        }
    }

    public void Dispose() => gate.Dispose();
}
