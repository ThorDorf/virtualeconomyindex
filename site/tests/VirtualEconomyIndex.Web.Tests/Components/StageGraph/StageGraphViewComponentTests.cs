using Microsoft.AspNetCore.Mvc.ViewComponents;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.StageGraph;

namespace VirtualEconomyIndex.Web.Tests.Components.StageGraph;

public sealed class StageGraphViewComponentTests
{
    [Fact]
    public void The_script_gets_every_digit_of_a_very_small_price()
    {
        var firstDay = new DateOnly(2026, 12, 1);
        decimal[] prices = [0.0043125m, 0.00000021m, 0.0099m, 1.23456m, 1234.5m, 2m, 3m, 4m];

        var result = new StageGraphViewComponent().Invoke([.. prices.Select((price, day) => new ChartPoint(firstDay.AddDays(day), price))]);

        var model = Assert.IsType<StageGraphViewModel>(Assert.IsType<ViewViewComponentResult>(result).ViewData!.Model);
        Assert.Equal("0.0043125 0.00000021 0.0099 1.2346 1234.5 2 3 4", model.Values);
    }
}
