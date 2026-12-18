using System.Security.Cryptography;
using System.Text;

namespace VirtualEconomyIndex.Web.Components.HeadScript;

/// <summary>
/// The inline script that applies the visitor's theme, change palette, display currency and advertising-free marker
/// before first paint (design document section 9.5, decisions HOST-2 and MON-7). The content is the embedded resource
/// <c>theme-head.js</c>, loaded once.
/// </summary>
/// <remarks>
/// The owner of the content security policy (architecture section 3.8) must add <see cref="ContentSecurityPolicyHash"/>
/// to <c>script-src</c>, and must allow <c>style</c> attributes.
/// </remarks>
public static class ThemeHeadScript
{
    private const string ResourceName = "VirtualEconomyIndex.Web.Components.HeadScript.theme-head.js";

    /// <summary>The exact script text, without the surrounding script element.</summary>
    public static string Content { get; } = LoadContent();

    /// <summary>The <c>script-src</c> source expression: <c>sha256-</c> plus the Base64 SHA-256 of <see cref="Content"/>.</summary>
    public static string ContentSecurityPolicyHash { get; } = "sha256-" + Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(Content)));

    private static string LoadContent()
    {
        using var stream = typeof(ThemeHeadScript).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"The embedded resource {ResourceName} is missing.");
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }
}
