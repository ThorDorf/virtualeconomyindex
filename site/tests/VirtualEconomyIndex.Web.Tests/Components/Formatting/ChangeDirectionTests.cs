using System.Globalization;
using VirtualEconomyIndex.Web.Components.Formatting;

namespace VirtualEconomyIndex.Web.Tests.Components.Formatting;

public sealed class ChangeDirectionTests
{
    private readonly DisplayFormatter formatter = DisplayFormatterFactory.Create();

    [Theory]
    [InlineData("0.04", ChangeDirection.Neutral)]
    [InlineData("0.05", ChangeDirection.Gain)]
    [InlineData("-0.04", ChangeDirection.Neutral)]
    [InlineData("-0.05", ChangeDirection.Loss)]
    [InlineData("0", ChangeDirection.Neutral)]
    [InlineData("4.1", ChangeDirection.Gain)]
    [InlineData("-12.3", ChangeDirection.Loss)]
    public void The_direction_is_decided_after_rounding_to_one_decimal(string value, ChangeDirection expected)
    {
        Assert.Equal(expected, formatter.GetChangeDirection(decimal.Parse(value, CultureInfo.InvariantCulture)));
    }

    [Fact]
    public void A_missing_change_is_missing()
    {
        Assert.Equal(ChangeDirection.Missing, formatter.GetChangeDirection(null));
    }

    [Fact]
    public void The_missing_value_markup_has_the_dash_and_the_hidden_words()
    {
        using var writer = new StringWriter();
        formatter.MissingValueHtml().WriteTo(writer, System.Text.Encodings.Web.HtmlEncoder.Default);

        Assert.Equal(
            "<span class=\"missing-value\" aria-hidden=\"true\">—</span><span class=\"visually-hidden\">No data</span>",
            writer.ToString());
    }
}
