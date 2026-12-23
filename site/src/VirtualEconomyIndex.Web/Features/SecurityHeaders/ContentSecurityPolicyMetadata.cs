namespace VirtualEconomyIndex.Web.Features.SecurityHeaders;

/// <summary>
/// Endpoint metadata that replaces the content security policy of the site for one endpoint, such as a chart that other sites may
/// show in a frame. It is read from the endpoint, so an answer from the output cache carries it too.
/// </summary>
public sealed record ContentSecurityPolicyMetadata(string Policy);
