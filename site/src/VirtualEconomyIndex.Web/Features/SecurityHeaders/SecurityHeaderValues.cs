namespace VirtualEconomyIndex.Web.Features.SecurityHeaders;

/// <summary>The header values computed once from <see cref="SecurityHeadersOptions"/> and <c>Advertising:Enabled</c>.</summary>
public sealed record SecurityHeaderValues(
    string StrictTransportSecurity,
    string ContentTypeOptions,
    string ReferrerPolicy,
    string PermissionsPolicy,
    string ContentSecurityPolicy)
{
    public static SecurityHeaderValues Create(SecurityHeadersOptions options, bool advertisingEnabled)
    {
        ArgumentNullException.ThrowIfNull(options);

        return new SecurityHeaderValues(
            options.StrictTransportSecurity,
            options.ContentTypeOptions,
            options.ReferrerPolicy,
            options.PermissionsPolicy,
            ContentSecurityPolicyBuilder.Build(options, advertisingEnabled));
    }
}
