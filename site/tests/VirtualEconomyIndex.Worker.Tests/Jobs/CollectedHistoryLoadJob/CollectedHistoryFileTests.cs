using System.Globalization;
using VirtualEconomyIndex.Worker.Jobs.CollectedHistoryLoadJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.CollectedHistoryLoadJob;

public sealed class CollectedHistoryFileTests
{
    [Fact]
    public void A_line_gives_one_point_per_day_with_a_price()
    {
        var series = CollectedHistoryFile.Parse("AK-47 | Redline (Field-Tested)\t2026-12-30\t12.5:7,,0.0325,3:0");

        Assert.Equal("AK-47 | Redline (Field-Tested)", series.Key);
        Assert.Equal(
            [
                new CollectedPoint(new DateOnly(2026, 12, 30), 12.5m, 7),
                new CollectedPoint(new DateOnly(2027, 1, 1), 0.0325m, null),
                new CollectedPoint(new DateOnly(2027, 1, 2), 3m, 0),
            ],
            series.Points);
    }

    [Fact]
    public void Prices_are_read_the_same_on_a_server_with_a_decimal_comma()
    {
        var culture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("da-DK");

            Assert.Equal(1234.5m, CollectedHistoryFile.Parse("key\t2026-12-30\t1234.5:1").Points.Single().Price);
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    [Fact]
    public void A_line_with_another_number_of_fields_is_refused() =>
        Assert.Throws<InvalidDataException>(() => CollectedHistoryFile.Parse("key\t2026-12-30"));

    [Fact]
    public void Unreadable_progress_starts_again() =>
        Assert.Empty(CollectedHistoryProgress.Parse("{ not json").Files);

    [Fact]
    public void A_replaced_file_starts_again_and_the_files_of_earlier_releases_are_forgotten()
    {
        var progress = new CollectedHistoryProgress();
        progress.For("a", 10).ReadCount = 5;
        progress.For("b", 10).ReadCount = 5;

        progress = CollectedHistoryProgress.Parse(progress.Serialise());
        progress.KeepOnly(["a"]);

        Assert.Equal(["a"], progress.Files.Keys);
        Assert.Equal(5, progress.For("a", 10).ReadCount);
        Assert.Equal(0, progress.For("a", 11).ReadCount);
    }
}
