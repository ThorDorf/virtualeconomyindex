using VirtualEconomyIndex.Web.Components.Formatting;

namespace VirtualEconomyIndex.Web.Tests.Components.Formatting;

public sealed class DisplayFormatterDateTests
{
    private readonly DisplayFormatter formatter = DisplayFormatterFactory.Create();
    private readonly DateTimeOffset moment = new(2026, 12, 16, 14, 5, 0, TimeSpan.Zero);

    [Fact]
    public void Every_date_form_of_section_5_4_is_printed()
    {
        Assert.Equal("16 Dec 2026", formatter.FormatDate(moment));
        Assert.Equal("16 Dec 2026, 14:05 UTC", formatter.FormatDateTime(moment));
        Assert.Equal("16 Dec", formatter.FormatAxisDate(moment));
        Assert.Equal("Dec 2026", formatter.FormatAxisMonth(moment));
        Assert.Equal("2026-12-16T14:05:00Z", formatter.FormatIsoDateTime(moment));
    }

    [Fact]
    public void A_single_digit_day_has_no_leading_zero_and_the_time_does()
    {
        var early = new DateTimeOffset(2027, 1, 3, 4, 7, 9, TimeSpan.Zero);

        Assert.Equal("3 Jan 2027", formatter.FormatDate(early));
        Assert.Equal("3 Jan 2027, 04:07 UTC", formatter.FormatDateTime(early));
        Assert.Equal("2027-01-03T04:07:09Z", formatter.FormatIsoDateTime(early));
    }

    [Fact]
    public void Values_with_an_offset_are_converted_to_Coordinated_Universal_Time_first()
    {
        var offset = new DateTimeOffset(2026, 12, 17, 0, 30, 0, TimeSpan.FromHours(2));

        Assert.Equal("16 Dec 2026", formatter.FormatDate(offset));
        Assert.Equal("16 Dec 2026, 22:30 UTC", formatter.FormatDateTime(offset));
        Assert.Equal("16 Dec", formatter.FormatAxisDate(offset));
        Assert.Equal("2026-12-16T22:30:00Z", formatter.FormatIsoDateTime(offset));
    }

    [Fact]
    public void The_current_culture_does_not_change_the_result()
    {
        var previous = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("da-DK");
            Assert.Equal("16 Dec 2026, 14:05 UTC", formatter.FormatDateTime(moment));
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = previous;
        }
    }
}
