using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewComponents;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Features.Validation.DemandTest;

namespace VirtualEconomyIndex.Web.Tests.Features.Validation.DemandTest;

public sealed class ValidationSlotViewComponentTests
{
    private const string FixedSentence =
        "This feature is not built yet. Leave your email address and we will send you one message when it opens. " +
        "We use the address for nothing else and delete it after that message, or after 12 months.";

    private static IViewComponentResult Invoke(DemandTestHost host, string slotName)
    {
        using var scope = host.Factory.Services.CreateScope();
        var localizer = new ExperimentWordingLocalizer(scope.ServiceProvider.GetRequiredService<IStringLocalizer<ValidationSlotViewComponent>>());
        var component = ActivatorUtilities.CreateInstance<ValidationSlotViewComponent>(scope.ServiceProvider, localizer);
        component.ViewComponentContext = new ViewComponentContext
        {
            ViewContext = new Microsoft.AspNetCore.Mvc.Rendering.ViewContext
            {
                ViewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary()),
            },
        };
        return component.Invoke(slotName);
    }

    [Fact]
    public void A_live_experiment_renders_one_form_per_arm_and_the_default_arm_for_visitors_without_script()
    {
        using var host = new DemandTestHost();

        var result = Assert.IsType<ViewViewComponentResult>(Invoke(host, DemandTestHost.SlotName));

        var model = Assert.IsType<ValidationSlotViewModel>(result.ViewData!.Model);
        var experiment = Assert.Single(model.Experiments);
        Assert.Equal(DemandTestHost.ExperimentKey, experiment.ExperimentKey);
        Assert.Equal("control:1,variant:1", experiment.ArmsAttribute);
        Assert.Equal(["control", "variant"], experiment.ArmForms.Select(form => form.ArmKey));
        Assert.Equal("control", experiment.DefaultForm?.ArmKey);
    }

    [Fact]
    public void The_fixed_sentence_is_in_every_rendered_form()
    {
        using var host = new DemandTestHost();

        var result = Assert.IsType<ViewViewComponentResult>(Invoke(host, DemandTestHost.SlotName));

        var experiment = Assert.Single(Assert.IsType<ValidationSlotViewModel>(result.ViewData!.Model).Experiments);
        Assert.All(experiment.ArmForms.Append(experiment.DefaultForm!), form => Assert.Equal(FixedSentence, form.FixedSentence));
        var formView = File.ReadAllText(Path.Combine(Styles.RepositoryPaths.SiteDirectory(), "src", "VirtualEconomyIndex.Web", "Features", "Validation", "DemandTest", "_DemandTestForm.cshtml"));
        Assert.Contains("@Model.FixedSentence", formView, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false, true, "2027-03-01", "2027-03-31")]
    [InlineData(true, false, "2027-03-01", "2027-03-31")]
    [InlineData(true, true, "2027-03-11", "2027-03-31")]
    [InlineData(true, true, "2027-02-01", "2027-03-09")]
    public void A_disabled_or_expired_experiment_renders_no_markup(bool enabled, bool experimentEnabled, string startsOn, string endsOn)
    {
        using var host = new DemandTestHost(enabled: enabled, experimentEnabled: experimentEnabled, startsOn: startsOn, endsOn: endsOn);

        var result = Assert.IsType<ContentViewComponentResult>(Invoke(host, DemandTestHost.SlotName));

        Assert.Equal(string.Empty, result.Content);
    }

    [Fact]
    public void An_experiment_without_its_wording_renders_no_markup()
    {
        using var host = new DemandTestHost();
        using var scope = host.Factory.Services.CreateScope();
        var component = ActivatorUtilities.CreateInstance<ValidationSlotViewComponent>(scope.ServiceProvider);

        var result = Assert.IsType<ContentViewComponentResult>(component.Invoke(DemandTestHost.SlotName));

        Assert.Equal(string.Empty, result.Content);
    }

    [Fact]
    public void An_unknown_slot_renders_no_markup()
    {
        using var host = new DemandTestHost();

        var result = Assert.IsType<ContentViewComponentResult>(Invoke(host, "movers-page-footer"));

        Assert.Equal(string.Empty, result.Content);
    }
}

/// <summary>The real resources plus the title, sentence and choice labels of the test experiment <c>val-e98</c>.</summary>
internal sealed class ExperimentWordingLocalizer(IStringLocalizer inner) : IStringLocalizer<ValidationSlotViewComponent>
{
    private static readonly Dictionary<string, string> Wording = new(StringComparer.Ordinal)
    {
        ["Title.val-e98"] = "Price alerts by email",
        ["Sentence.val-e98"] = "Get one email when an item crosses a price you set.",
        ["Choice.val-e98.alerts"] = "Price alerts",
        ["Choice.val-e98.portfolio"] = "Portfolio value",
    };

    public LocalizedString this[string name] =>
        Wording.TryGetValue(name, out var value) ? new LocalizedString(name, value) : inner[name];

    public LocalizedString this[string name, params object[] arguments] =>
        Wording.TryGetValue(name, out var value) ? new LocalizedString(name, value) : inner[name, arguments];

    public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => inner.GetAllStrings(includeParentCultures);
}
