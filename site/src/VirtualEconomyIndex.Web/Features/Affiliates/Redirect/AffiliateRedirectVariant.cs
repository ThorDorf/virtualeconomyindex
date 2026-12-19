namespace VirtualEconomyIndex.Web.Features.Affiliates.Redirect;

/// <summary>The outcome of resolving the <c>item</c> and <c>variant</c> query values: <see cref="IsFound"/> false means status 404.</summary>
public sealed record AffiliateRedirectVariant(bool IsFound, int? VariantIdentifier)
{
    public static AffiliateRedirectVariant NotFound { get; } = new(false, null);

    public static AffiliateRedirectVariant NoVariant { get; } = new(true, null);
}
