using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Hosting;

/// <summary>
/// The <c>ForwardedHeaders</c> configuration section: the networks whose <c>X-Forwarded-For</c> and
/// <c>X-Forwarded-Proto</c> headers are trusted (architecture section 3.8). <c>appsettings.json</c> lists the loopback
/// networks <c>127.0.0.0/8</c> and <c>::1/128</c>.
/// </summary>
public sealed class ForwardedHeadersHostOptions
{
    public const string SectionName = "ForwardedHeaders";

    /// <summary>Networks in CIDR notation, for example <c>127.0.0.0/8</c>.</summary>
    [Required]
    public IList<string> KnownNetworks { get; } = [];
}
