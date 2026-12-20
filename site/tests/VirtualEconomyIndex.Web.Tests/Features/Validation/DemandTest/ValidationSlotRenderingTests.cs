using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;

namespace VirtualEconomyIndex.Web.Tests.Features.Validation.DemandTest;

public sealed class ValidationSlotRenderingTests
{
    public const string FixedSentence =
        "This feature is not built yet. Leave your email address and we will send you one message when it opens. We use the address for nothing else and delete it after that message, or after 12 months.";

    [Fact]
    public async Task An_enabled_experiment_inside_its_dates_renders_one_template_per_arm_in_the_format_of_the_script()
    {
        using var host = new DemandTestHost();

        var html = await host.RenderSlotAsync();

        var document = new HtmlParser().ParseDocument(html);
        var element = Assert.Single(document.QuerySelectorAll("[data-validation-experiment]"));
        Assert.Equal("val-e99", element.GetAttribute("data-validation-experiment"));
        Assert.Equal("control:1,variant:2.5", element.GetAttribute("data-validation-arms"));
        Assert.Equal("random", element.GetAttribute("data-validation-rule"));
        var templates = element.QuerySelectorAll("template[data-validation-arm]");
        Assert.Equal(["control", "variant"], templates.Select(template => template.GetAttribute("data-validation-arm")).OfType<string>().ToArray());
    }

    [Fact]
    public async Task Every_rendered_form_shows_the_fixed_sentence_the_label_the_button_and_a_hidden_honeypot()
    {
        using var host = new DemandTestHost(defaultArm: "control");

        var html = await host.RenderSlotAsync();

        var document = new HtmlParser().ParseDocument(html);
        var forms = document.QuerySelectorAll("form.demand-test__form")
            .Concat(document.QuerySelectorAll("template").SelectMany(template => ((IHtmlTemplateElement)template).Content.QuerySelectorAll("form.demand-test__form")))
            .ToList();
        // Two templates and the default arm inside noscript (an HTML parser with scripting off parses noscript content as markup).
        Assert.Equal(3, forms.Count);
        foreach (var form in forms)
        {
            var section = form.ParentElement!;
            Assert.Equal(FixedSentence, form.QuerySelector("p.demand-test__fixed")!.TextContent.Trim());
            Assert.Equal("Not built yet", section.QuerySelector(".demand-test__label")!.TextContent.Trim());
            Assert.Equal("Notify me", form.QuerySelector("button")!.TextContent.Trim());
            Assert.Equal("post", form.GetAttribute("method"));
            Assert.Equal("/validation/sign-ups/", form.GetAttribute("action"));
            Assert.Equal("email", form.QuerySelector("input[name=Email]")!.GetAttribute("type"));
            var trap = form.QuerySelector("div.demand-test__trap")!;
            Assert.True(trap.HasAttribute("hidden"));
            Assert.NotNull(trap.QuerySelector("input[name=Website]"));
        }

        Assert.Contains("Title of control", html, StringComparison.Ordinal);
        Assert.Contains("Title of variant", html, StringComparison.Ordinal);
        Assert.Equal(3, forms.Select(form => form.QuerySelector("button")).OfType<IElement>().Count());
    }

    [Fact]
    public async Task The_form_carries_the_experiment_the_arm_the_slot_and_the_configured_choices()
    {
        using var host = new DemandTestHost();

        var html = await host.RenderSlotAsync();

        var variant = (IHtmlTemplateElement)new HtmlParser().ParseDocument(html).QuerySelector("template[data-validation-arm=variant]")!;
        var fragment = variant.Content;
        Assert.Equal("val-e99", fragment.QuerySelector("input[name=ExperimentKey]")!.GetAttribute("value"));
        Assert.Equal("variant", fragment.QuerySelector("input[name=ArmKey]")!.GetAttribute("value"));
        Assert.Equal("slot-a", fragment.QuerySelector("input[name=SlotName]")!.GetAttribute("value"));
        Assert.Equal(["email-alert", "telegram-alert"], fragment.QuerySelectorAll("input[name=Choices]").Select(input => input.GetAttribute("value")).OfType<string>().ToArray());
        Assert.Contains("Label of telegram-alert", fragment.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Without_script_only_the_default_arm_is_shown_and_only_inside_noscript()
    {
        using var host = new DemandTestHost(defaultArm: "variant");

        var html = await host.RenderSlotAsync();

        var document = new HtmlParser().ParseDocument(html);
        var noscript = Assert.Single(document.QuerySelectorAll("noscript"));
        Assert.Contains("Title of variant", noscript.InnerHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("Title of control", noscript.InnerHtml, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Without_a_default_arm_nothing_is_shown_without_script()
    {
        using var host = new DemandTestHost();

        var html = await host.RenderSlotAsync();

        Assert.DoesNotContain("<noscript", html, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false, "2027-03-01", "2027-03-31", DemandTestHost.SlotName)]
    [InlineData(true, "2027-03-11", "2027-03-31", DemandTestHost.SlotName)]
    [InlineData(true, "2027-03-01", "2027-03-09", DemandTestHost.SlotName)]
    [InlineData(true, "2027-03-01", "2027-03-31", "unknown-slot")]
    public async Task A_disabled_expired_not_started_or_unknown_experiment_renders_no_markup(bool enabled, string startsOn, string endsOn, string slotName)
    {
        using var host = new DemandTestHost(enabled: enabled, startsOn: startsOn, endsOn: endsOn, defaultArm: "control");

        var html = await host.RenderSlotAsync(slotName);

        Assert.True(string.IsNullOrWhiteSpace(html), html);
    }

    [Fact]
    public async Task The_last_day_of_the_experiment_still_renders()
    {
        using var host = new DemandTestHost(startsOn: "2027-03-01", endsOn: "2027-03-10");

        var html = await host.RenderSlotAsync();

        Assert.Contains("data-validation-experiment", html, StringComparison.Ordinal);
    }
}
