using System.Net;
using VirtualEconomyIndex.Web.Features.HostingProbe;

namespace VirtualEconomyIndex.Web.Tests.Features.HostingProbe;

public sealed class HostingProbeEndpointTests
{
    private static Uri ProbeUri(string? key) => new(
        key is null ? HostingProbeEndpoint.Path : $"{HostingProbeEndpoint.Path}?key={Uri.EscapeDataString(key)}",
        UriKind.Relative);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("wrong-key")]
    [InlineData(HostingProbeTestHost.OwnerKey + "x")]
    public async Task A_wrong_or_missing_key_gives_404(string? key)
    {
        using var host = new HostingProbeTestHost();
        using var client = host.Factory.CreateClient();

        using var response = await client.GetAsync(ProbeUri(key));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Empty(host.OutboundHandler.Requests);
    }

    [Fact]
    public async Task No_configured_key_gives_404_whatever_key_is_sent()
    {
        using var host = new HostingProbeTestHost(ownerKey: string.Empty);
        using var client = host.Factory.CreateClient();

        using var response = await client.GetAsync(ProbeUri(string.Empty));
        using var responseWithKey = await client.GetAsync(ProbeUri(HostingProbeTestHost.OwnerKey));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, responseWithKey.StatusCode);
    }

    [Fact]
    public async Task The_right_key_gives_200_plain_text_with_every_line_label()
    {
        using var host = new HostingProbeTestHost();
        using var client = host.Factory.CreateClient();

        using var response = await client.GetAsync(ProbeUri(HostingProbeTestHost.OwnerKey));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/plain", response.Content.Headers.ContentType?.MediaType);
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Equal("noindex", Assert.Single(response.Headers.GetValues("X-Robots-Tag")));
        Assert.False(response.Headers.Contains("Set-Cookie"));

        var lines = (await response.Content.ReadAsStringAsync()).TrimEnd('\n').Split('\n');
        foreach (var label in HostingProbeLabels.All)
        {
            Assert.Contains(lines, line => line.StartsWith(label + ":", StringComparison.Ordinal) || line.StartsWith(label + " ", StringComparison.Ordinal));
        }

        Assert.Equal(HostingProbeLabels.All.Count + 1, lines.Length);
    }

    [Fact]
    public async Task The_lines_report_process_app_data_outbound_calls_and_client_address()
    {
        using var host = new HostingProbeTestHost();
        using var client = host.Factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, ProbeUri(HostingProbeTestHost.OwnerKey));
        request.Headers.Add("X-Forwarded-For", "203.0.113.7");

        using var response = await client.SendAsync(request);
        var lines = (await response.Content.ReadAsStringAsync()).TrimEnd('\n').Split('\n');

        Assert.Contains(lines, line => line.StartsWith($"{HostingProbeLabels.Process}: {(Environment.Is64BitProcess ? "64-bit" : "32-bit")}", StringComparison.Ordinal));
        Assert.Contains(lines, line => line.StartsWith($"{HostingProbeLabels.HostingModel}: not under IIS (server TestServer", StringComparison.Ordinal));
        Assert.Contains(lines, line => line.StartsWith($"{HostingProbeLabels.WorkingSet}: ", StringComparison.Ordinal) && line.EndsWith(" MB", StringComparison.Ordinal));
        Assert.Contains(lines, line => line.StartsWith($"{HostingProbeLabels.AppDataWritable}: yes", StringComparison.Ordinal));
        Assert.Empty(Directory.EnumerateFileSystemEntries(host.AppDataDirectory));
        Assert.Contains(lines, line => line.StartsWith($"{HostingProbeLabels.OutboundHttps} {HostingProbeTestHost.ReachableUrl}: 200 OK in ", StringComparison.Ordinal));
        Assert.Contains(lines, line => line.StartsWith($"{HostingProbeLabels.OutboundHttps} {HostingProbeTestHost.FailingUrl}: error: HttpRequestException: No such host is known.", StringComparison.Ordinal));
        Assert.All(host.OutboundHandler.Requests, request => Assert.Equal("VirtualEconomyIndex-HostingProbe", request.Headers.UserAgent.ToString()));
        // The test server's connection comes from a trusted network, so the forwarded-headers middleware applies the header.
        Assert.StartsWith($"{HostingProbeLabels.ClientAddress}: 203.0.113.7 (X-Forwarded-For header: none; X-Original-For header: ", lines[^1], StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_database_lines_show_an_error_text_when_the_database_is_closed()
    {
        using var host = new HostingProbeTestHost();
        using var client = host.Factory.CreateClient();

        using var response = await client.GetAsync(ProbeUri(HostingProbeTestHost.OwnerKey));
        var lines = (await response.Content.ReadAsStringAsync()).TrimEnd('\n').Split('\n');

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        foreach (var label in new[] { HostingProbeLabels.MySqlServer, HostingProbeLabels.DatabaseSize, HostingProbeLabels.RoundTripMedian, HostingProbeLabels.BulkInsert })
        {
            Assert.Contains(lines, line => line.StartsWith($"{label}: error: ", StringComparison.Ordinal));
        }
    }

    [Fact]
    public async Task An_unwritable_app_data_folder_is_reported_not_thrown()
    {
        var blockingFile = Path.Combine(Path.GetTempPath(), "virtualeconomyindex-probe-file-" + Guid.NewGuid().ToString("N"));
        await File.WriteAllTextAsync(blockingFile, "a file where the folder should be");
        try
        {
            using var host = new HostingProbeTestHost(appDataDirectory: blockingFile);
            using var client = host.Factory.CreateClient();

            var body = await client.GetStringAsync(ProbeUri(HostingProbeTestHost.OwnerKey));

            Assert.Contains($"{HostingProbeLabels.AppDataWritable}: no ({blockingFile}): ", body, StringComparison.Ordinal);
        }
        finally
        {
            File.Delete(blockingFile);
        }
    }
}
