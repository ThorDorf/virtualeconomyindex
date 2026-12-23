using VirtualEconomyIndex.Web.Components.Checkbox;

namespace VirtualEconomyIndex.Web.Tests.Components.Checkbox;

public sealed class CheckboxViewComponentTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Rejects_a_missing_name(string? name)
    {
        Assert.ThrowsAny<ArgumentException>(() => new CheckboxViewComponent().Invoke(name!, "Email me"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Rejects_a_missing_label(string? label)
    {
        Assert.ThrowsAny<ArgumentException>(() => new CheckboxViewComponent().Invoke("email-me", label!));
    }

    [Fact]
    public void The_defaults_are_the_value_true_unchecked_enabled_without_error()
    {
        var model = BuildModel(new CheckboxViewComponent().Invoke("email-me", "Email me"));

        Assert.Equal("email-me", model.Name);
        Assert.Equal("Email me", model.Label);
        Assert.Equal("true", model.Value);
        Assert.False(model.Checked);
        Assert.False(model.Disabled);
        Assert.Equal("email-me", model.Identifier);
        Assert.Null(model.Error);
        Assert.Null(model.DescribedBy);
    }

    [Fact]
    public void The_given_values_are_passed_through()
    {
        var model = BuildModel(new CheckboxViewComponent().Invoke(
            "alert-options",
            "Email me",
            value: "email",
            isChecked: true,
            disabled: true,
            identifier: "alerts",
            error: "Tick this box."));

        Assert.Equal("email", model.Value);
        Assert.True(model.Checked);
        Assert.True(model.Disabled);
        Assert.Equal("alerts", model.Identifier);
        Assert.Equal("Tick this box.", model.Error);
    }

    [Fact]
    public void An_error_is_tied_to_the_input_through_describedby()
    {
        var model = BuildModel(new CheckboxViewComponent().Invoke("email-me", "Email me", identifier: "alerts", error: "Tick this box."));

        Assert.Equal("alerts-error", model.ErrorIdentifier);
        Assert.Equal("alerts-error", model.DescribedBy);
    }

    [Theory]
    [InlineData(" ")]
    [InlineData("")]
    public void A_blank_identifier_and_a_blank_error_fall_back_to_the_name_and_to_no_error(string blank)
    {
        var model = BuildModel(new CheckboxViewComponent().Invoke("email-me", "Email me", identifier: blank, error: blank));

        Assert.Equal("email-me", model.Identifier);
        Assert.Null(model.Error);
        Assert.Null(model.DescribedBy);
    }

    private static CheckboxViewModel BuildModel(Microsoft.AspNetCore.Mvc.IViewComponentResult result)
    {
        var viewResult = Assert.IsType<Microsoft.AspNetCore.Mvc.ViewComponents.ViewViewComponentResult>(result);
        return Assert.IsType<CheckboxViewModel>(viewResult.ViewData?.Model);
    }
}
