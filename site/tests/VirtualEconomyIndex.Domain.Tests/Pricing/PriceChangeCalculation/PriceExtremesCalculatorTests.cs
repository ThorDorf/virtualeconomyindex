using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Domain.Tests.Pricing.PriceChangeCalculation;

public sealed class PriceExtremesCalculatorTests
{
    [Fact]
    public void Find_gives_the_extremes_with_the_earliest_date_on_a_tie()
    {
        List<DailyClose> closes =
        [
            new(new DateOnly(2026, 12, 1), 30.00m),
            new(new DateOnly(2026, 12, 2), 33.00m),
            new(new DateOnly(2026, 12, 3), 33.00m),
            new(new DateOnly(2026, 12, 4), 29.00m),
        ];

        PriceExtremes? extremes = PriceExtremesCalculator.Find(closes);

        Assert.NotNull(extremes);
        Assert.Equal(new DailyClose(new DateOnly(2026, 12, 2), 33.00m), extremes.High);
        Assert.Equal(new DailyClose(new DateOnly(2026, 12, 4), 29.00m), extremes.Low);
        Assert.Equal(new DateOnly(2026, 12, 1), extremes.FirstObservationDate);
    }

    [Fact]
    public void Find_uses_the_earliest_date_on_a_low_tie_even_when_it_comes_later_in_the_list()
    {
        List<DailyClose> closes =
        [
            new(new DateOnly(2026, 12, 5), 10.00m),
            new(new DateOnly(2026, 12, 2), 10.00m),
        ];

        PriceExtremes? extremes = PriceExtremesCalculator.Find(closes);

        Assert.NotNull(extremes);
        Assert.Equal(new DateOnly(2026, 12, 2), extremes.Low.Date);
        Assert.Equal(new DateOnly(2026, 12, 2), extremes.High.Date);
        Assert.Equal(new DateOnly(2026, 12, 2), extremes.FirstObservationDate);
    }

    [Fact]
    public void Find_gives_null_for_an_empty_list() =>
        Assert.Null(PriceExtremesCalculator.Find([]));

    [Fact]
    public void Find_gives_the_single_close_as_both_extremes_for_one_day() =>
        Assert.Equal(
            new PriceExtremes(new DailyClose(new DateOnly(2026, 12, 1), 7m), new DailyClose(new DateOnly(2026, 12, 1), 7m), new DateOnly(2026, 12, 1)),
            PriceExtremesCalculator.Find([new DailyClose(new DateOnly(2026, 12, 1), 7m)]));
}
