using System.Text.Json;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Features.Analytics.MorningEmail;

/// <summary>Keeps the one address the morning email goes to, in App_Data, which the web server never hands out.</summary>
public sealed class MorningEmailAddressStore(IHostEnvironment environment, IOptions<MorningEmailOptions> options)
{
    private sealed record Stored(string Address);

    private string FilePath => Path.Combine(environment.ContentRootPath, options.Value.AddressFile);

    /// <summary>The address, or null when there is none and so no email.</summary>
    public async Task<string?> ReadAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(FilePath))
        {
            return null;
        }

        await using var file = File.OpenRead(FilePath);
        return (await JsonSerializer.DeserializeAsync<Stored>(file, cancellationToken: cancellationToken))?.Address;
    }

    /// <summary>Keeps <paramref name="address"/>; null ends the emails.</summary>
    public async Task WriteAsync(string? address, CancellationToken cancellationToken)
    {
        if (address is null)
        {
            File.Delete(FilePath);
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        await File.WriteAllTextAsync(FilePath, JsonSerializer.Serialize(new Stored(address)), cancellationToken);
    }
}
