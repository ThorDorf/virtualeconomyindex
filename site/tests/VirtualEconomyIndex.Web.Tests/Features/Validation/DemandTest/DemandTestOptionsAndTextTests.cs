using VirtualEconomyIndex.Web.Features.Validation.DemandTest;

namespace VirtualEconomyIndex.Web.Tests.Features.Validation.DemandTest;

public sealed class DemandTestOptionsAndTextTests
{
    [Fact]
    public void The_fixed_sentence_is_the_text_of_the_task_word_for_word()
    {
        var text = new DemandTestText();

        Assert.Equal(ValidationSlotRenderingTests.FixedSentence, text.FixedSentence);
        Assert.Equal("Not built yet", text.NotBuiltYetLabel);
        Assert.Equal("Notify me", text.SubmitButton);
    }

    [Fact]
    public void Text_that_an_experiment_does_not_have_is_null_and_an_arm_text_wins_over_the_experiment_text()
    {
        var text = new DemandTestText();

        Assert.Null(text.Title("val-e00", "control"));
        Assert.Null(text.Sentence("val-e00", "control"));
        Assert.Equal("email-alert", text.ChoiceLabel("val-e00", "email-alert"));
    }

    [Fact]
    public void A_correct_configuration_is_valid()
    {
        var options = new DemandTestContentOptions();
        options.Slots["slot-a"] = ["val-e99"];
        options.Experiments["val-e99"] = new();
        options.Experiments["val-e99"].Choices.AddRange(["email-alert", "telegram-alert"]);

        Assert.True(new DemandTestContentOptionsValidator().Validate(null, options).Succeeded);
    }

    [Fact]
    public void Wrong_keys_and_unknown_experiments_are_reported()
    {
        var options = new DemandTestContentOptions();
        options.Slots["Slot A"] = ["val-e99"];
        options.Slots[new string('a', 33)] = [];
        options.Experiments["val-e01"] = new();
        options.Experiments["val-e01"].Choices.AddRange(["Bad Choice", "ok", "ok"]);
        options.Experiments["val-e01"].Arms.AddRange([new() { Name = "a", IsDefault = true }, new() { Name = "b", IsDefault = true }]);

        var result = new DemandTestContentOptionsValidator().Validate(null, options);

        Assert.True(result.Failed);
        var failures = string.Join('\n', result.Failures!);
        Assert.Contains("slot name", failures, StringComparison.Ordinal);
        Assert.Contains("val-e99", failures, StringComparison.Ordinal);
        Assert.Contains("Bad Choice", failures, StringComparison.Ordinal);
        Assert.Contains("used twice", failures, StringComparison.Ordinal);
        Assert.Contains("IsDefault", failures, StringComparison.Ordinal);
    }

    [Fact]
    public void Choices_that_do_not_fit_the_column_are_reported()
    {
        var options = new DemandTestContentOptions();
        options.Experiments["val-e01"] = new();
        options.Experiments["val-e01"].Choices.AddRange(Enumerable.Range(0, 30).Select(number => $"choice-number-{number}"));

        Assert.True(new DemandTestContentOptionsValidator().Validate(null, options).Failed);
    }

    [Theory]
    [InlineData("Name@Example.com", "name@example.com")]
    [InlineData("  a.b+tag@sub.example.co.uk ", "a.b+tag@sub.example.co.uk")]
    [InlineData("x@y", null)]
    [InlineData("@example.com", null)]
    [InlineData(null, null)]
    public void Addresses_are_trimmed_lower_cased_and_checked(string? value, string? expected)
    {
        Assert.Equal(expected, DemandTestSignUpEndpoint.NormalizeEmail(value));
    }

    [Fact]
    public void The_defaults_keep_the_sign_up_12_months_as_the_fixed_sentence_says()
    {
        var options = new DemandTestOptions();

        Assert.Equal(12, options.RetentionMonths);
        Assert.True(options.MaximumBodyBytes > 0);
    }
}
