namespace VirtualEconomyIndex.Web.Features.SecurityHeaders;

/// <summary>
/// The <c>Security:ContentSecurityPolicy</c> section. The <c>Additional*Sources</c> lists are appended only when
/// <c>Advertising:Enabled</c> is true (architecture section 3.8); several fragments may fill them at their own index
/// ranges (monetisation workstream).
/// </summary>
public sealed class ContentSecurityPolicySourcesOptions
{
    /// <summary>
    /// Hashes of static inline scripts allowed in <c>script-src</c>, each written as <c>sha256-&lt;Base64&gt;</c>
    /// without quotes; always added. Empty until the inline head script exists (workstream DES).
    /// </summary>
    public IList<string> ScriptHashes { get; } = [];

    public IList<string> AdditionalScriptSources { get; } = [];

    public IList<string> AdditionalStyleSources { get; } = [];

    public IList<string> AdditionalImageSources { get; } = [];

    public IList<string> AdditionalFontSources { get; } = [];

    public IList<string> AdditionalConnectSources { get; } = [];

    public IList<string> AdditionalFrameSources { get; } = [];

    /// <summary>The <c>Analytics*Sources</c> lists are appended only when <c>Analytics:GoogleAnalyticsEnabled</c> is true.</summary>
    public IList<string> AnalyticsScriptSources { get; } = [];

    public IList<string> AnalyticsImageSources { get; } = [];

    public IList<string> AnalyticsConnectSources { get; } = [];
}
