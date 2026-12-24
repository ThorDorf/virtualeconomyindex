namespace VirtualEconomyIndex.Web.Features.SecurityHeaders;

/// <summary>The header values computed once from <see cref="SecurityHeadersOptions"/> and the advertising and analytics switches.</summary>
public sealed record SecurityHeaderValues(
    string StrictTransportSecurity,
    string ContentTypeOptions,
    string ReferrerPolicy,
    string PermissionsPolicy,
    string ContentSecurityPolicy,
    string AdvertisingContentSecurityPolicy,
    string FramedContentSecurityPolicy)
{
    public static SecurityHeaderValues Create(SecurityHeadersOptions options, bool advertisingEnabled, bool analyticsEnabled = false)
    {
        ArgumentNullException.ThrowIfNull(options);

        return new SecurityHeaderValues(
            options.StrictTransportSecurity,
            options.ContentTypeOptions,
            options.ReferrerPolicy,
            options.PermissionsPolicy,
            ContentSecurityPolicyBuilder.Build(options, advertisingEnabled: false, analyticsEnabled),
            ContentSecurityPolicyBuilder.Build(options, advertisingEnabled, analyticsEnabled),
            ContentSecurityPolicyBuilder.Build(options, advertisingEnabled, analyticsEnabled, mayBeFramed: true));
    }
}
