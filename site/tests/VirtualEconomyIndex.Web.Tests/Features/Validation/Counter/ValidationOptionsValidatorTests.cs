using VirtualEconomyIndex.Web.Features.Validation.Counter;

namespace VirtualEconomyIndex.Web.Tests.Features.Validation.Counter;

public sealed class ValidationOptionsValidatorTests
{
    private static ValidationOptions Create(Action<ExperimentOptions>? change = null, string key = "val-e06")
    {
        var experiment = new ExperimentOptions { Enabled = true, StartsOn = new DateOnly(2027, 1, 1), EndsOn = new DateOnly(2027, 2, 1) };
        experiment.Arms.Add(new ArmOptions { Name = "control", Weight = 1 });
        experiment.Arms.Add(new ArmOptions { Name = "variant", Weight = 2 });
        experiment.Events.Add("exposure");
        change?.Invoke(experiment);
        var options = new ValidationOptions();
        options.Experiments[key] = experiment;
        return options;
    }

    private static bool IsValid(ValidationOptions options) => new ValidationOptionsValidator().Validate(null, options).Succeeded;

    [Fact]
    public void A_complete_registry_is_valid() => Assert.True(IsValid(Create()));

    [Fact]
    public void An_empty_registry_is_valid() => Assert.True(IsValid(new ValidationOptions()));

    [Theory]
    [InlineData("VAL-E06")]
    [InlineData("val_e06")]
    [InlineData("val e06")]
    [InlineData("-val")]
    [InlineData("val--e06")]
    [InlineData("this-key-is-longer-than-forty-characters-by-a-lot")]
    public void An_experiment_key_that_is_not_lower_case_with_hyphens_is_invalid(string key) => Assert.False(IsValid(Create(key: key)));

    [Fact]
    public void Dates_in_the_wrong_order_are_invalid() => Assert.False(IsValid(Create(experiment => experiment.EndsOn = experiment.StartsOn.AddDays(-1))));

    [Fact]
    public void An_experiment_without_arms_or_events_is_invalid()
    {
        Assert.False(IsValid(Create(experiment => experiment.Arms.Clear())));
        Assert.False(IsValid(Create(experiment => experiment.Events.Clear())));
    }

    [Fact]
    public void A_zero_weight_a_repeated_arm_and_a_bad_event_name_are_invalid()
    {
        Assert.False(IsValid(Create(experiment => experiment.Arms[0].Weight = 0)));
        Assert.False(IsValid(Create(experiment => experiment.Arms[1].Name = "control")));
        Assert.False(IsValid(Create(experiment => experiment.Events.Add("Click"))));
    }
}
