using System.Net;
using System.Text.RegularExpressions;

namespace VirtualEconomyIndex.Web.Seo.LaunchChecklist.Checks;

/// <summary>Reads the few things the checks need from the HTML the site writes.</summary>
internal static partial class HtmlHead
{
    public static string? CanonicalAddress(string html) => FindAttribute(html, LinkTag(), "rel", "canonical", "href");

    public static string? RobotsDirective(string html) => FindAttribute(html, MetaTag(), "name", "robots", "content");

    public static IEnumerable<string> JsonLdBlocks(string html) => JsonLdScript().Matches(html).Select(match => match.Groups[1].Value);

    private static string? FindAttribute(string html, Regex tags, string keyName, string keyValue, string valueName)
    {
        foreach (Match tag in tags.Matches(html))
        {
            var attributes = Attribute().Matches(tag.Value)
                .DistinctBy(match => match.Groups[1].Value, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(match => match.Groups[1].Value, match => WebUtility.HtmlDecode(match.Groups[2].Value), StringComparer.OrdinalIgnoreCase);
            if (attributes.TryGetValue(keyName, out var key) && string.Equals(key, keyValue, StringComparison.OrdinalIgnoreCase))
            {
                return attributes.GetValueOrDefault(valueName);
            }
        }

        return null;
    }

    [GeneratedRegex("<link\\s[^>]*>", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex LinkTag();

    [GeneratedRegex("<meta\\s[^>]*>", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex MetaTag();

    [GeneratedRegex("([a-zA-Z-]+)=\"([^\"]*)\"", RegexOptions.CultureInvariant)]
    private static partial Regex Attribute();

    [GeneratedRegex("<script\\s+type=\"application/ld\\+json\"[^>]*>(.*?)</script>", RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex JsonLdScript();
}
