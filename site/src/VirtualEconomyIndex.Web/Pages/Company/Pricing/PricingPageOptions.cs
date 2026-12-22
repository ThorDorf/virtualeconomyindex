namespace VirtualEconomyIndex.Web.Pages.Company.Pricing;

/// <summary>Switches of the pricing page, bound from <c>Pages:Pricing</c>.</summary>
public sealed class PricingPageOptions
{
    public const string SectionName = "Pages:Pricing";

    /// <summary>Serves <c>/pricing/</c> before billing exists. Chart range links point to the page.</summary>
    public bool PreLaunchEnabled { get; set; }
}
