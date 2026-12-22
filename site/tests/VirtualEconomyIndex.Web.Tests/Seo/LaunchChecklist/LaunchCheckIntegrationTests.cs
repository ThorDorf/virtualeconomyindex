using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Composition.Commands;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Seo.LaunchChecklist;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Seo.LaunchChecklist;

/// <summary>The command against the one Web host with the sample database; every request stays in the test server.</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class LaunchCheckIntegrationTests(DatabaseFixture fixture)
{
    [Fact]
    public async Task No_check_fails_and_the_host_redirect_check_is_skipped_for_the_loopback_origin()
    {
        using var host = new HostingWebApplicationFactory(fixture.ConnectionString, new Dictionary<string, string?>
        {
            ["IndexNow:Enabled"] = "true",
            ["IndexNow:Key"] = "0123456789abcdef0123456789abcdef",
        });
        TestServer? server = null;
        using var factory = host.WithWebHostBuilder(builder => builder.ConfigureTestServices(services => services
            .AddHttpClient(LaunchCheckHostCommand.HttpClientName)
            .ConfigurePrimaryHttpMessageHandler(() => server!.CreateHandler())));
        server = factory.Server;

        await using var scope = factory.Services.CreateAsyncScope();
        var command = scope.ServiceProvider.GetServices<IHostCommand>().OfType<LaunchCheckHostCommand>().Single();
        using var output = new StringWriter();
        var exitCode = await command.RunAsync(["http://localhost"], output, CancellationToken.None);

        var text = output.ToString();
        Assert.True(exitCode == 0, text);
        Assert.Contains("MANUAL HostRedirectCheck: skipped", text, StringComparison.Ordinal);
        Assert.Equal(8, text.Split('\n').Count(line => line.StartsWith("PASS ", StringComparison.Ordinal)));
    }
}
