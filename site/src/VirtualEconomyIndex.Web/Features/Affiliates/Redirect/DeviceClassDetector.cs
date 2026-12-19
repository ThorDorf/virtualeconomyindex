using VirtualEconomyIndex.Domain.Accounts;

namespace VirtualEconomyIndex.Web.Features.Affiliates.Redirect;

/// <summary>
/// Derives the <see cref="DeviceClass"/> of a click from the client hint <c>Sec-CH-UA-Mobile</c> and the user agent (data model section
/// 2.6). The user agent is read and forgotten; it is never stored or logged.
/// </summary>
public static class DeviceClassDetector
{
    public const string MobileClientHintHeader = "Sec-CH-UA-Mobile";

    private const string MobileClientHintTrue = "?1";
    private const string MobileClientHintFalse = "?0";

    private static readonly string[] TabletTokens = ["iPad", "Tablet", "Kindle", "Silk/", "PlayBook"];
    private static readonly string[] MobileTokens = ["Mobi", "iPhone", "iPod", "Android", "Windows Phone", "BlackBerry", "Opera Mini"];

    public static DeviceClass Detect(string? mobileClientHint, string? userAgent)
    {
        var hint = mobileClientHint?.Trim();
        if (hint == MobileClientHintTrue)
        {
            return DeviceClass.Mobile;
        }

        if (!string.IsNullOrWhiteSpace(userAgent))
        {
            if (ContainsAny(userAgent, TabletTokens) || IsAndroidTablet(userAgent))
            {
                return DeviceClass.Tablet;
            }

            if (ContainsAny(userAgent, MobileTokens))
            {
                return DeviceClass.Mobile;
            }

            return DeviceClass.Desktop;
        }

        return hint == MobileClientHintFalse ? DeviceClass.Desktop : DeviceClass.Unknown;
    }

    /// <summary>An Android browser that does not say <c>Mobile</c> is a tablet.</summary>
    private static bool IsAndroidTablet(string userAgent)
    {
        return userAgent.Contains("Android", StringComparison.OrdinalIgnoreCase)
            && !userAgent.Contains("Mobile", StringComparison.OrdinalIgnoreCase);
    }

    private static bool ContainsAny(string userAgent, string[] tokens)
    {
        return tokens.Any(token => userAgent.Contains(token, StringComparison.OrdinalIgnoreCase));
    }
}
