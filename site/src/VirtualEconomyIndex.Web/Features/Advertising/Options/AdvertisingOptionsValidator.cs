using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.AdvertisingSlot;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Features.Advertising.Options;

internal sealed class AdvertisingOptionsValidator : IValidateOptions<AdvertisingOptions>
{
    private const int MaximumInContentSlots = 2;

    public ValidateOptionsResult Validate(string? name, AdvertisingOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var failures = new List<string>();
        if (options.Enabled && options.Network != AdvertisingNetworkName.None)
        {
            // Task MON-016 builds the script of a network and takes this rule away; until then every slot would stay an empty box.
            failures.Add($"Advertising:Network is {options.Network}, but the site cannot show its advertisements yet.");
        }

        if (options.Enabled
            && options.Network != AdvertisingNetworkName.None
            && string.IsNullOrWhiteSpace(options.Networks.GetValueOrDefault(options.Network)?.PublisherIdentifier))
        {
            failures.Add($"Advertising:Networks:{options.Network}:PublisherIdentifier is empty.");
        }

        foreach (var (pageType, slots) in options.PageTypes)
        {
            foreach (var (slot, placement) in slots)
            {
                var highest = slot == AdvertisingSlotName.InContent ? MaximumInContentSlots : 1;
                if (placement.MaximumPerPage < 1 || placement.MaximumPerPage > highest)
                {
                    failures.Add($"Advertising:PageTypes:{pageType}:{slot}:MaximumPerPage must be from 1 to {highest}.");
                }
            }
        }

        // Decision MON-4: nothing above a calculator on a phone, and nothing fixed over it while the visitor types.
        if (options.PageTypes.TryGetValue(ToolPageModel.PageType, out var tool)
            && (IsShown(tool, AdvertisingSlotName.Anchor) || tool.GetValueOrDefault(AdvertisingSlotName.Leaderboard)?.Mobile == true))
        {
            failures.Add("Advertising:PageTypes:Tool may not show the anchor, nor the leaderboard on a phone (decision MON-4).");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    private static bool IsShown(Dictionary<AdvertisingSlotName, AdvertisingPlacementOptions> slots, AdvertisingSlotName slot) =>
        slots.GetValueOrDefault(slot) is { } placement && (placement.Desktop || placement.Mobile);
}
