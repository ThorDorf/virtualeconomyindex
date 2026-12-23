using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.AdvertisingSlot;
using VirtualEconomyIndex.Web.Features.Advertising.AdSense;
using VirtualEconomyIndex.Web.Features.Consent;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Features.Advertising.Options;

internal sealed class AdvertisingOptionsValidator(IOptions<ConsentOptions> consent) : IValidateOptions<AdvertisingOptions>
{
    private const int MaximumInContentSlots = 2;

    public ValidateOptionsResult Validate(string? name, AdvertisingOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var failures = new List<string>();
        if (AdSenseAccount.Publisher(options) is { } publisher && !AdSenseAccount.IsValidPublisher(publisher))
        {
            failures.Add("Advertising:Networks:AdSense:PublisherIdentifier must be \"pub-\" and sixteen digits.");
        }

        if (options.ShowsNetwork)
        {
            ValidateNetwork(options, failures);
            if (!consent.Value.Enabled)
            {
                failures.Add("Advertising:Network needs Consent:Enabled.");
            }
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

    private static void ValidateNetwork(AdvertisingOptions options, List<string> failures)
    {
        if (options.Network != AdvertisingNetworkName.AdSense)
        {
            failures.Add($"Advertising:Network is {options.Network}, but the site can only show the advertisements of AdSense.");
            return;
        }

        if (AdSenseAccount.Publisher(options) is null)
        {
            failures.Add("Advertising:Networks:AdSense:PublisherIdentifier is empty.");
        }

        var network = options.Networks.GetValueOrDefault(AdvertisingNetworkName.AdSense);
        if (!AdSenseAccount.IsValidUnit(network?.AdUnitIdentifier ?? string.Empty))
        {
            failures.Add("Advertising:Networks:AdSense:AdUnitIdentifier must be the number of an advertising unit.");
        }

        if (!Uri.TryCreate(network?.ScriptUrl, UriKind.Absolute, out var script) || script.Scheme != Uri.UriSchemeHttps)
        {
            failures.Add("Advertising:Networks:AdSense:ScriptUrl must be an absolute https address.");
        }

        // Google allows an advertisement that stays in view on desktop only (support.google.com/adsense/answer/10734935).
        foreach (var pageType in options.PageTypes.Where(pageType => IsShown(pageType.Value, AdvertisingSlotName.Anchor)))
        {
            failures.Add($"Advertising:PageTypes:{pageType.Key}:Anchor may not be shown with AdSense.");
        }
    }

    private static bool IsShown(Dictionary<AdvertisingSlotName, AdvertisingPlacementOptions> slots, AdvertisingSlotName slot) =>
        slots.GetValueOrDefault(slot) is { } placement && (placement.Desktop || placement.Mobile);
}
