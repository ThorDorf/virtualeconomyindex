using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.AdvertisingSlot;
using VirtualEconomyIndex.Web.Components.Layout;

namespace VirtualEconomyIndex.Web.Tests.Components.AdvertisingSlot;

/// <summary>The default rule of decision MON-7 and the binding of the <c>Advertising</c> keys (architecture document section 8).</summary>
public sealed class DefaultAdvertisingSlotPolicyTests
{
    [Fact]
    public void The_defaults_render_no_slot()
    {
        var options = Bind(new Dictionary<string, string?>());

        Assert.False(options.Enabled);
        Assert.Equal("None", options.Network);
        Assert.All(Enum.GetValues<AdvertisingSlotName>(), slot => Assert.False(options.IsSlotEnabled(slot)));
        Assert.All(Enum.GetValues<AdvertisingSlotName>(), slot => Assert.False(CreatePolicy(options).IsRendered(slot, CreateViewContext())));
    }

    [Fact]
    public void A_slot_is_rendered_only_when_advertising_and_the_slot_are_enabled()
    {
        var options = Bind(new Dictionary<string, string?>
        {
            ["Advertising:Enabled"] = "true",
            ["Advertising:Slots:InContent:Enabled"] = "true",
            ["Advertising:Slots:Rail:Enabled"] = "false",
        });
        var policy = CreatePolicy(options);

        Assert.True(policy.IsRendered(AdvertisingSlotName.InContent, CreateViewContext()));
        Assert.False(policy.IsRendered(AdvertisingSlotName.Rail, CreateViewContext()));
        Assert.False(policy.IsRendered(AdvertisingSlotName.Leaderboard, CreateViewContext()));
    }

    [Fact]
    public void Advertising_switched_off_wins_over_an_enabled_slot()
    {
        var options = Bind(new Dictionary<string, string?>
        {
            ["Advertising:Enabled"] = "false",
            ["Advertising:Slots:Leaderboard:Enabled"] = "true",
        });

        Assert.False(CreatePolicy(options).IsRendered(AdvertisingSlotName.Leaderboard, CreateViewContext()));
    }

    [Fact]
    public void Hide_advertising_in_view_data_wins_over_configuration()
    {
        var options = Bind(new Dictionary<string, string?>
        {
            ["Advertising:Enabled"] = "true",
            ["Advertising:Slots:Leaderboard:Enabled"] = "true",
        });
        var viewContext = CreateViewContext();
        viewContext.ViewData[LayoutViewDataKeys.HideAdvertising] = true;

        Assert.False(CreatePolicy(options).IsRendered(AdvertisingSlotName.Leaderboard, viewContext));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_override_replaces_configuration_and_hide_advertising(bool rendered)
    {
        var options = Bind(new Dictionary<string, string?>
        {
            ["Advertising:Enabled"] = rendered ? "false" : "true",
            ["Advertising:Slots:Rail:Enabled"] = rendered ? "false" : "true",
        });
        var viewContext = CreateViewContext();
        viewContext.ViewData[LayoutViewDataKeys.HideAdvertising] = rendered;
        viewContext.HttpContext.Items[AdvertisingSlotOverride.ItemKey] = new AdvertisingSlotOverride(rendered, "None");

        Assert.Equal(rendered, CreatePolicy(options).IsRendered(AdvertisingSlotName.Rail, viewContext));
    }

    [Fact]
    public void The_policy_is_registered_only_when_no_other_policy_is()
    {
        var configuration = new ConfigurationBuilder().Build();
        var services = new ServiceCollection();
        services.AddScoped<IAdvertisingSlotPolicy, AlwaysRenderedPolicy>();

        services.AddAdvertisingSlots(configuration);

        var registration = Assert.Single(services, service => service.ServiceType == typeof(IAdvertisingSlotPolicy));
        Assert.Equal(typeof(AlwaysRenderedPolicy), registration.ImplementationType);
        Assert.Equal(ServiceLifetime.Scoped, registration.Lifetime);
    }

    [Fact]
    public void The_default_policy_is_registered_scoped()
    {
        var services = new ServiceCollection();

        services.AddAdvertisingSlots(new ConfigurationBuilder().Build());

        var registration = Assert.Single(services, service => service.ServiceType == typeof(IAdvertisingSlotPolicy));
        Assert.Equal(typeof(DefaultAdvertisingSlotPolicy), registration.ImplementationType);
        Assert.Equal(ServiceLifetime.Scoped, registration.Lifetime);
    }

    [Theory]
    [InlineData(AdvertisingSlotName.Leaderboard, "leaderboard")]
    [InlineData(AdvertisingSlotName.Rail, "rail")]
    [InlineData(AdvertisingSlotName.InContent, "in-content")]
    [InlineData(AdvertisingSlotName.AfterContent, "after-content")]
    [InlineData(AdvertisingSlotName.Anchor, "anchor")]
    public void Slot_names_become_kebab_case(AdvertisingSlotName slot, string expected)
    {
        Assert.Equal(expected, AdvertisingSlotViewComponent.ToKebabName(slot));
    }

    private static AdvertisingSlotOptions Bind(Dictionary<string, string?> settings)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection();
        services.AddAdvertisingSlots(configuration);
        using var provider = services.BuildServiceProvider();
        return provider.GetRequiredService<IOptions<AdvertisingSlotOptions>>().Value;
    }

    private static DefaultAdvertisingSlotPolicy CreatePolicy(AdvertisingSlotOptions options) =>
        new(new StaticOptionsMonitor(options));

    private static ViewContext CreateViewContext() => new()
    {
        HttpContext = new DefaultHttpContext(),
        ViewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary()),
    };

    private sealed class AlwaysRenderedPolicy : IAdvertisingSlotPolicy
    {
        public bool IsRendered(AdvertisingSlotName slot, ViewContext viewContext) => true;
    }

    private sealed class StaticOptionsMonitor(AdvertisingSlotOptions value) : IOptionsMonitor<AdvertisingSlotOptions>
    {
        public AdvertisingSlotOptions CurrentValue => value;

        public AdvertisingSlotOptions Get(string? name) => value;

        public IDisposable? OnChange(Action<AdvertisingSlotOptions, string?> listener) => null;
    }
}
