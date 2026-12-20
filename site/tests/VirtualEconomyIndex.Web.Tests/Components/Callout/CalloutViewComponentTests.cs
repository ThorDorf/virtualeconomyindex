using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewComponents;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Components.Callout;
using VirtualEconomyIndex.Web.Components.TagHelpers;

namespace VirtualEconomyIndex.Web.Tests.Components.Callout;

public sealed class CalloutViewComponentTests
{
    private static readonly HtmlString Body = new("Body text.");

    [Fact]
    public void Rejects_a_missing_body()
    {
        Assert.Throws<ArgumentNullException>(() => CreateComponent().Invoke(null!));
    }

    [Fact]
    public void The_default_variant_is_information_with_the_info_icon_and_no_title()
    {
        var model = BuildModel(CreateComponent().Invoke(Body));

        Assert.Equal(CalloutVariant.Information, model.Variant);
        Assert.Equal("information", model.VariantClass);
        Assert.Equal(IconNames.Info, model.IconName);
        Assert.Null(model.Title);
        Assert.Same(Body, model.Body);
    }

    [Fact]
    public void The_warning_variant_prints_the_warning_word_and_the_alert_icon()
    {
        var model = BuildModel(CreateComponent().Invoke(Body, CalloutVariant.Warning));

        Assert.Equal("warning", model.VariantClass);
        Assert.Equal(IconNames.AlertTriangle, model.IconName);
        Assert.Equal("Warning", model.Title);
    }

    [Fact]
    public void The_takeaways_variant_prints_the_key_takeaways_word_and_the_list_icon()
    {
        var model = BuildModel(CreateComponent().Invoke(Body, CalloutVariant.Takeaways));

        Assert.Equal("takeaways", model.VariantClass);
        Assert.Equal(IconNames.List, model.IconName);
        Assert.Equal("Key takeaways", model.Title);
    }

    [Fact]
    public void A_given_title_replaces_the_variant_word()
    {
        var model = BuildModel(CreateComponent().Invoke(Body, CalloutVariant.Warning, "Read the listings first"));

        Assert.Equal("Read the listings first", model.Title);
        Assert.Equal(IconNames.AlertTriangle, model.IconName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void A_blank_title_keeps_the_default(string? title)
    {
        var model = BuildModel(CreateComponent().Invoke(Body, CalloutVariant.Takeaways, title));

        Assert.Equal("Key takeaways", model.Title);
    }

    private static CalloutViewComponent CreateComponent() => new(new FakeLocalizer());

    private static CalloutViewModel BuildModel(IViewComponentResult result)
    {
        var viewResult = Assert.IsType<ViewViewComponentResult>(result);
        return Assert.IsType<CalloutViewModel>(viewResult.ViewData?.Model);
    }

    private sealed class FakeLocalizer : IStringLocalizer<CalloutViewComponent>
    {
        private static readonly Dictionary<string, string> Values = new()
        {
            ["WarningTitle"] = "Warning",
            ["TakeawaysTitle"] = "Key takeaways",
        };

        public LocalizedString this[string name] => new(name, Values.GetValueOrDefault(name, name));

        public LocalizedString this[string name, params object[] arguments] => this[name];

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }
}
