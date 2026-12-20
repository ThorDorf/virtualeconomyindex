using VirtualEconomyIndex.Web.Components.Badge;

namespace VirtualEconomyIndex.Web.Tests.Components.Badge;

public sealed class BadgeViewComponentTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Rejects_a_missing_text(string? text)
    {
        Assert.ThrowsAny<ArgumentException>(() => new BadgeViewComponent().Invoke(text!));
    }

    [Fact]
    public void The_default_variant_is_neutral()
    {
        var model = BuildModel(new BadgeViewComponent().Invoke("Lowest"));

        Assert.Equal("Lowest", model.Text);
        Assert.Equal(BadgeVariant.Neutral, model.Variant);
        Assert.Equal("neutral", model.VariantClass);
    }

    [Theory]
    [InlineData(BadgeVariant.Neutral, "neutral")]
    [InlineData(BadgeVariant.Gain, "gain")]
    [InlineData(BadgeVariant.Loss, "loss")]
    [InlineData(BadgeVariant.Warning, "warning")]
    [InlineData(BadgeVariant.Accent, "accent")]
    public void The_variant_class_is_the_lower_case_variant_name(BadgeVariant variant, string expectedClass)
    {
        var model = BuildModel(new BadgeViewComponent().Invoke("New", variant));

        Assert.Equal(variant, model.Variant);
        Assert.Equal(expectedClass, model.VariantClass);
    }

    private static BadgeViewModel BuildModel(Microsoft.AspNetCore.Mvc.IViewComponentResult result)
    {
        var viewResult = Assert.IsType<Microsoft.AspNetCore.Mvc.ViewComponents.ViewViewComponentResult>(result);
        return Assert.IsType<BadgeViewModel>(viewResult.ViewData?.Model);
    }
}
