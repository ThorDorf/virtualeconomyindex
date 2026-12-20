using System.Globalization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Web.Features.Validation.Counter;
using VirtualEconomyIndex.Web.Features.Validation.DemandTest;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Features.Validation.DemandTest;

/// <summary>
/// The Web host with one demand test <c>val-e99</c> in the slot <c>slot-a</c> (arms <c>control</c> and <c>variant</c>, choices
/// <c>email-alert</c> and <c>telegram-alert</c>), a fixed clock, and the page <c>/test-slot/?name=...</c> that renders the
/// slot view component (no page of the site holds a slot yet).
/// </summary>
public sealed class DemandTestHost : IDisposable
{
    public const string ExperimentKey = "val-e99";

    public const string SlotName = "slot-a";

    public const string SlotPath = "/test-slot/";

    public static readonly DateTimeOffset Now = new(2027, 3, 10, 12, 0, 0, TimeSpan.Zero);

    private readonly HostingWebApplicationFactory baseFactory;

    public DemandTestHost(
        IDemandTestSignUpWriter? signUpWriter = null,
        IValidationEventWriter? eventWriter = null,
        string? connectionString = null,
        bool migrate = false,
        bool enabled = true,
        string startsOn = "2027-03-01",
        string endsOn = "2027-03-31",
        string? defaultArm = null)
    {
        var settings = new Dictionary<string, string?>
        {
            ["Database:MigrateAtStart"] = migrate ? "true" : "false",
            ["Validation:Enabled"] = "true",
            [$"Validation:Experiments:{ExperimentKey}:Enabled"] = enabled ? "true" : "false",
            [$"Validation:Experiments:{ExperimentKey}:StartsOn"] = startsOn,
            [$"Validation:Experiments:{ExperimentKey}:EndsOn"] = endsOn,
            [$"Validation:Experiments:{ExperimentKey}:Arms:0:Name"] = "control",
            [$"Validation:Experiments:{ExperimentKey}:Arms:0:Weight"] = "1",
            [$"Validation:Experiments:{ExperimentKey}:Arms:0:IsDefault"] = (defaultArm == "control") ? "true" : "false",
            [$"Validation:Experiments:{ExperimentKey}:Arms:1:Name"] = "variant",
            [$"Validation:Experiments:{ExperimentKey}:Arms:1:Weight"] = "2.5",
            [$"Validation:Experiments:{ExperimentKey}:Arms:1:IsDefault"] = (defaultArm == "variant") ? "true" : "false",
            [$"Validation:Experiments:{ExperimentKey}:Events:0"] = "exposure",
            [$"Validation:Experiments:{ExperimentKey}:Events:1"] = DemandTestSignUpEndpoint.SignUpEventName,
            [$"Validation:Experiments:{ExperimentKey}:Choices:0"] = "email-alert",
            [$"Validation:Experiments:{ExperimentKey}:Choices:1"] = "telegram-alert",
            [$"Validation:Slots:{SlotName}:0"] = ExperimentKey,
        };
        baseFactory = new HostingWebApplicationFactory(connectionString, settings);
        Factory = baseFactory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
        {
            services.AddSingleton<TimeProvider>(new FakeTimeProvider(Now));
            services.AddSingleton<DemandTestText>(new TestText());
            services.AddSingleton<Microsoft.AspNetCore.Hosting.IStartupFilter>(new SlotPageStartupFilter());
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

    public Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> Factory { get; }

    public async Task<string> RenderSlotAsync(string name = SlotName)
    {
        using var client = Factory.CreateClient();
        return await client.GetStringAsync(new Uri($"{SlotPath}?name={name}", UriKind.Relative));
    }

    public static Task<HttpResponseMessage> PostAsync(HttpClient client, IEnumerable<KeyValuePair<string, string>> fields) =>
        client.PostAsync(new Uri(DemandTestSignUpEndpoint.Path, UriKind.Relative), new FormUrlEncodedContent(fields));

    public static List<KeyValuePair<string, string>> ValidFields(string email = "Reader@Example.com", string arm = "control", params string[] choices)
    {
        var fields = new List<KeyValuePair<string, string>>
        {
            new(DemandTestFormModel.ExperimentKeyField, ExperimentKey),
            new(DemandTestFormModel.ArmKeyField, arm),
            new(DemandTestFormModel.SlotNameField, SlotName),
            new(DemandTestFormModel.EmailField, email),
            new(DemandTestFormModel.HoneypotField, string.Empty),
        };
        fields.AddRange(choices.Select(choice => new KeyValuePair<string, string>(DemandTestFormModel.ChoicesField, choice)));
        return fields;
    }

    public void Dispose()
    {
        Factory.Dispose();
        baseFactory.Dispose();
    }

    /// <summary>The real fixed text, and test text for <c>val-e99</c>.</summary>
    private sealed class TestText : DemandTestText
    {
        public override string? Title(string experimentKey, string armName) =>
            experimentKey == ExperimentKey ? string.Create(CultureInfo.InvariantCulture, $"Title of {armName}") : null;

        public override string? Sentence(string experimentKey, string armName) =>
            experimentKey == ExperimentKey ? "One sentence." : null;

        public override string ChoiceLabel(string experimentKey, string choice) => $"Label of {choice}";
    }

    private sealed class SlotPageStartupFilter : Microsoft.AspNetCore.Hosting.IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Map(SlotPath.TrimEnd('/'), branch => branch.Run(async context =>
            {
                var result = new ViewComponentResult
                {
                    ViewComponentName = "ValidationSlot",
                    Arguments = new { name = context.Request.Query["name"].ToString() },
                    ViewData = new ViewDataDictionary(context.RequestServices.GetRequiredService<IModelMetadataProvider>(), new ModelStateDictionary()),
                    TempData = context.RequestServices.GetRequiredService<ITempDataDictionaryFactory>().GetTempData(context),
                };
                await result.ExecuteResultAsync(new ActionContext(context, new RouteData(), new ActionDescriptor()));
            }));
            next(app);
        };
    }
}

public sealed class RecordingSignUpWriter(bool result = true) : IDemandTestSignUpWriter
{
    public List<DemandTestSignUpRecord> Records { get; } = [];

    public Task<bool> TryInsertAsync(DemandTestSignUpRecord record, CancellationToken cancellationToken)
    {
        lock (Records)
        {
            Records.Add(record);
        }

        return Task.FromResult(result);
    }
}

public sealed class RecordingEventWriter : IValidationEventWriter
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
