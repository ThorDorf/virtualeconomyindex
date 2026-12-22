using System.Globalization;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Ingestion.Connectors.PathOfExile;

/// <inheritdoc cref="IPathOfExileExchangeClient"/>
public sealed class PathOfExileExchangeClient(IHttpClientFactory httpClientFactory, IOptionsMonitor<PathOfExileOptions> options) : IPathOfExileExchangeClient
{
    public async Task<PathOfExileHour?> GetHourAsync(string connectorName, DateTime startsAtUtc, CancellationToken cancellationToken)
    {
        PathOfExileOptions settings = options.Get(connectorName);
        string hour = new DateTimeOffset(startsAtUtc).ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        using HttpClient client = httpClientFactory.CreateClient(connectorName);
        using HttpResponseMessage response = await client.GetAsync(new Uri(settings.HourPath.Replace("{0}", hour, StringComparison.Ordinal), UriKind.Relative), cancellationToken);
        response.EnsureSuccessStatusCode();
        await using Stream body = await response.Content.ReadAsStreamAsync(cancellationToken);
        return await PathOfExileResponseParser.ParseAsync(body, startsAtUtc, settings, cancellationToken);
    }
}
