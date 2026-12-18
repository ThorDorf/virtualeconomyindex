using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Web.Features.Validation.Counter;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Features.Validation.Counter;

/// <summary>The Web host with one registered experiment <c>val-e99</c> (arms <c>control</c> and <c>variant</c>, events <c>exposure</c>, <c>click</c>, <c>arrival</c>), a fixed clock and a given writer.</summary>
public sealed class ValidationTestHost : IDisposable
{
    public const string ExperimentKey = "val-e99";

    public static readonly DateTimeOffset Now = new(2027, 3, 10, 12, 0, 0, TimeSpan.Zero);

    private readonly HostingWebApplicationFactory baseFactory;

    public ValidationTestHost(
        IValidationEventWriter? writer = null,
        string? connectionString = null,
        string startsOn = "2027-03-01",
        string endsOn = "2027-03-31",
        int permitLimit = 60,
        bool migrate = false)
    {
        baseFactory = new HostingWebApplicationFactory(connectionString, new Dictionary<string, string?>
        {
            ["Database:MigrateAtStart"] = migrate ? "true" : "false",
            ["Validation:Enabled"] = "true",
            ["Validation:EventRateLimit:PermitLimit"] = permitLimit.ToString(System.Globalization.CultureInfo.InvariantCulture),
            [$"Validation:Experiments:{ExperimentKey}:Enabled"] = "true",
            [$"Validation:Experiments:{ExperimentKey}:StartsOn"] = startsOn,
            [$"Validation:Experiments:{ExperimentKey}:EndsOn"] = endsOn,
            [$"Validation:Experiments:{ExperimentKey}:Arms:0:Name"] = "control",
            [$"Validation:Experiments:{ExperimentKey}:Arms:0:Weight"] = "1",
            [$"Validation:Experiments:{ExperimentKey}:Arms:1:Name"] = "variant",
            [$"Validation:Experiments:{ExperimentKey}:Arms:1:Weight"] = "1",
            [$"Validation:Experiments:{ExperimentKey}:Events:0"] = "exposure",
            [$"Validation:Experiments:{ExperimentKey}:Events:1"] = "click",
            [$"Validation:Experiments:{ExperimentKey}:Events:2"] = "arrival",
            ["CrawlerLogs:Crawlers:Googlebot:UserAgentToken"] = "Googlebot",
        });
        Factory = baseFactory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
        {
            services.AddSingleton<TimeProvider>(new FakeTimeProvider(Now));
            if (writer is not null)
            {
                services.AddSingleton(writer);
            }
        }));
    }

    public WebApplicationFactory<Program> Factory { get; }

    public static HttpClient CreateClient(WebApplicationFactory<Program> factory, string? userAgent = null)
    {
        var client = factory.CreateClient();
        if (userAgent is not null)
        {
            client.DefaultRequestHeaders.UserAgent.ParseAdd(userAgent);
        }

        return client;
    }

    public static Task<HttpResponseMessage> PostAsync(HttpClient client, string? experimentKey, string? armKey, string? eventName)
    {
        return client.PostAsJsonAsync(new Uri(ValidationEventEndpoint.Path, UriKind.Relative), new { experimentKey, armKey, eventName });
    }

    public void Dispose()
    {
        Factory.Dispose();
        baseFactory.Dispose();
    }
}

public sealed class RecordingWriter : IValidationEventWriter
{
    public List<(DateOnly Date, string Experiment, string Arm, string Event)> Calls { get; } = [];

    public Task IncrementAsync(DateOnly eventDate, string experimentKey, string armKey, string eventName, CancellationToken cancellationToken)
    {
        lock (Calls)
        {
            Calls.Add((eventDate, experimentKey, armKey, eventName));
        }

        return Task.CompletedTask;
    }
}
