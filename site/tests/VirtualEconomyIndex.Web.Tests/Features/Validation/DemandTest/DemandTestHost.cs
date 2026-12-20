using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Web.Features.Validation.Counter;
using VirtualEconomyIndex.Web.Features.Validation.DemandTest;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Features.Validation.DemandTest;

/// <summary>
/// The Web host with one demand test <c>val-e98</c> in the slot <c>item-page-sidebar</c> (arms <c>control</c>, the default,
/// and <c>variant</c>; choices <c>alerts</c> and <c>portfolio</c>), a fixed clock and the given writers.
/// </summary>
public sealed class DemandTestHost : IDisposable
{
    public const string ExperimentKey = "val-e98";
    public const string SlotName = "item-page-sidebar";

    public static readonly DateTimeOffset Now = new(2027, 3, 10, 12, 0, 0, TimeSpan.Zero);

    private readonly HostingWebApplicationFactory baseFactory;

    public DemandTestHost(
        ISignUpWriter? signUpWriter = null,
        IValidationEventWriter? eventWriter = null,
        string? connectionString = null,
        bool enabled = true,
        bool experimentEnabled = true,
        string startsOn = "2027-03-01",
        string endsOn = "2027-03-31",
        bool migrate = false)
    {
        baseFactory = new HostingWebApplicationFactory(connectionString, new Dictionary<string, string?>
        {
            ["Database:MigrateAtStart"] = migrate ? "true" : "false",
            ["Validation:Enabled"] = enabled ? "true" : "false",
            [$"Validation:Slots:{SlotName}:0"] = ExperimentKey,
            [$"Validation:Experiments:{ExperimentKey}:Enabled"] = experimentEnabled ? "true" : "false",
            [$"Validation:Experiments:{ExperimentKey}:StartsOn"] = startsOn,
            [$"Validation:Experiments:{ExperimentKey}:EndsOn"] = endsOn,
            [$"Validation:Experiments:{ExperimentKey}:Arms:0:Name"] = "control",
            [$"Validation:Experiments:{ExperimentKey}:Arms:0:Weight"] = "1",
            [$"Validation:Experiments:{ExperimentKey}:Arms:0:IsDefault"] = "true",
            [$"Validation:Experiments:{ExperimentKey}:Arms:1:Name"] = "variant",
            [$"Validation:Experiments:{ExperimentKey}:Arms:1:Weight"] = "1",
            [$"Validation:Experiments:{ExperimentKey}:Events:0"] = "exposure",
            [$"Validation:Experiments:{ExperimentKey}:Choices:0"] = "alerts",
            [$"Validation:Experiments:{ExperimentKey}:Choices:1"] = "portfolio",
        });
        Factory = baseFactory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
        {
            services.AddSingleton<TimeProvider>(new FakeTimeProvider(Now));
            if (signUpWriter is not null)
            {
                services.AddSingleton(signUpWriter);
            }

            if (eventWriter is not null)
            {
                services.AddSingleton(eventWriter);
            }
        }));
    }

    public WebApplicationFactory<Program> Factory { get; }

    public static Task<HttpResponseMessage> PostAsync(HttpClient client, IEnumerable<KeyValuePair<string, string>> fields) =>
        client.PostAsync(new Uri(SignUpEndpoint.Path, UriKind.Relative), new FormUrlEncodedContent(fields));

    public static List<KeyValuePair<string, string>> ValidFields(string email = "Visitor@Example.com") =>
    [
        new("experiment", ExperimentKey),
        new("arm", "variant"),
        new("page-type", SlotName),
        new("email", email),
        new("choices", "alerts"),
        new("choices", "unknown-choice"),
        new("website", string.Empty),
    ];

    public void Dispose()
    {
        Factory.Dispose();
        baseFactory.Dispose();
    }
}

/// <summary>An in-memory sign-up store that refuses a second address per experiment, like the unique key.</summary>
public sealed class InMemorySignUpWriter : ISignUpWriter
{
    public List<(SignUpRequest Request, DateTime CreatedAtUtc, DateTime DeleteAfterUtc)> Rows { get; } = [];

    public Task<bool> InsertAsync(SignUpRequest request, DateTime createdAtUtc, DateTime deleteAfterUtc, CancellationToken cancellationToken)
    {
        lock (Rows)
        {
            if (Rows.Any(row => row.Request.ExperimentKey == request.ExperimentKey && row.Request.NormalizedEmail == request.NormalizedEmail))
            {
                return Task.FromResult(false);
            }

            Rows.Add((request, createdAtUtc, deleteAfterUtc));
            return Task.FromResult(true);
        }
    }
}
