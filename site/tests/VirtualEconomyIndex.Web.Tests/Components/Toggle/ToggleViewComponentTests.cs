using VirtualEconomyIndex.Web.Components.Toggle;

namespace VirtualEconomyIndex.Web.Tests.Components.Toggle;

public sealed class ToggleViewComponentTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Rejects_a_missing_name(string? name)
    {
        Assert.ThrowsAny<ArgumentException>(() => new ToggleViewComponent().Invoke(name!, "Show prices"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Rejects_a_missing_label(string? label)
    {
        Assert.ThrowsAny<ArgumentException>(() => new ToggleViewComponent().Invoke("show-prices", label!));
    }

    [Fact]
    public void The_view_model_takes_the_name_as_identifier_when_none_is_given()
    {
        var model = BuildModel(new ToggleViewComponent().Invoke("show-prices", "Show prices"));

        Assert.Equal("show-prices", model.Identifier);
        Assert.False(model.Checked);
        Assert.False(model.Disabled);
        Assert.Null(model.EnhanceKey);
    }

    [Fact]
    public void The_view_model_takes_the_given_identifier_and_enhance_key()
    {
        var model = BuildModel(new ToggleViewComponent().Invoke(
            "change-palette",
            "Blue and orange for change",
            isChecked: true,
            disabled: true,
            identifier: "palette-switch",
            enhanceKey: "change-palette"));

        Assert.Equal("palette-switch", model.Identifier);
        Assert.True(model.Checked);
        Assert.True(model.Disabled);
        Assert.Equal("change-palette", model.EnhanceKey);
    }

    [Fact]
    public void A_blank_identifier_falls_back_to_the_name()
    {
        var model = BuildModel(new ToggleViewComponent().Invoke("show-prices", "Show prices", identifier: " "));

        Assert.Equal("show-prices", model.Identifier);
    }

    private static ToggleViewModel BuildModel(Microsoft.AspNetCore.Mvc.IViewComponentResult result)
    {
        var viewResult = Assert.IsType<Microsoft.AspNetCore.Mvc.ViewComponents.ViewViewComponentResult>(result);
        return Assert.IsType<ToggleViewModel>(viewResult.ViewData?.Model);
    }
}
