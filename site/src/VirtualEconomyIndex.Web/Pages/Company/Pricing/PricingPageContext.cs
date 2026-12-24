namespace VirtualEconomyIndex.Web.Pages.Company.Pricing;

/// <summary>What a pricing page section is built from (convention W11).</summary>
public sealed record PricingPageContext(bool IsYearly, string CurrencyCode, bool IsBillingEnabled);
