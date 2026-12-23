using VirtualEconomyIndex.Web.Components.AdvertisingSlot;
using VirtualEconomyIndex.Web.Tests.Pages.Tools;

namespace VirtualEconomyIndex.Web.Tests.Features.Advertising;

/// <summary>Decision MON-4 on a real calculator: nothing above it.</summary>
public sealed class ToolPageSlotTests
{
    [Fact]
    public async Task A_calculator_has_no_slot_above_it()
    {
        using var host = new ToolPageHost(settings: new Dictionary<string, string?>(
            Enum.GetNames<AdvertisingSlotName>().Select(slot => KeyValuePair.Create($"Advertising:Slots:{slot}:Enabled", (string?)"true")))
        {
            ["Advertising:Enabled"] = "true",
        });

        var document = await host.GetAsync("/cs2/tools/steam-fee-calculator/");

        Assert.Equal(["advertising-slot advertising-slot--after-content"], document.QuerySelectorAll(".advertising-slot").Select(slot => slot.ClassName));
    }
}
