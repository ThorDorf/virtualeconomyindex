using System.Text.RegularExpressions;
using VirtualEconomyIndex.Web.Features.Advertising.Options;

namespace VirtualEconomyIndex.Web.Features.Advertising.AdSense;

/// <summary>
/// The Google AdSense account of the site: <c>Advertising:Networks:AdSense:PublisherIdentifier</c>, "pub-" and sixteen digits. Once it
/// is set, the site proves its ownership to Google in ads.txt and in a tag in the head, also while advertising is switched off: Google
/// reviews a site before it may show an advertisement.
/// </summary>
public static partial class AdSenseAccount
{
    /// <summary>Google's own identifier in ads.txt, the same for every publisher.</summary>
    private const string CertificationAuthorityIdentifier = "f08c47fec0942fa0";

    public static bool IsValidPublisher(string identifier) => PublisherPattern().IsMatch(identifier);

    public static bool IsValidUnit(string identifier) => UnitPattern().IsMatch(identifier);

    /// <summary>The identifier of the publisher, or null while the site has no account.</summary>
    public static string? Publisher(AdvertisingOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return options.Networks.GetValueOrDefault(AdvertisingNetworkName.AdSense)?.PublisherIdentifier is { Length: > 0 } identifier ? identifier : null;
    }

    public static string AdsTxtRecord(string publisher) => $"google.com, {publisher}, DIRECT, {CertificationAuthorityIdentifier}";

    /// <summary>The form of the identifier that tags and scripts use.</summary>
    public static string Client(string publisher) => "ca-" + publisher;

    [GeneratedRegex(@"\Apub-[0-9]{16}\z")]
    private static partial Regex PublisherPattern();

    [GeneratedRegex(@"\A[0-9]{6,20}\z")]
    private static partial Regex UnitPattern();
}
