using VirtualEconomyIndex.Web.Components.Navigation;

namespace VirtualEconomyIndex.Web.Pages.Company.Pricing;

/// <summary>The footer link "Pricing", supplied only while there is something to buy (<c>Features:Billing</c>).</summary>
public sealed class PricingNavigationEntryProvider(IConfiguration configuration) : INavigationEntryProvider
{
    private static readonly NavigationEntry Link =
        new(NavigationArea.Footer, "PricingLabel", typeof(PricingNavigationEntryProvider), PricingModel.PricingPath, 74, "/about/");

    public ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<NavigationEntry>>(
            configuration.GetValue<bool>(PricingModel.BillingEnabledKey) ? [Link] : []);
}
