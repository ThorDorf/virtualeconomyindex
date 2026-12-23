using System.Text;

namespace VirtualEconomyIndex.Worker.Distribution.Core;

/// <summary>The address a post leads to, tagged so that the visits of each channel can be counted.</summary>
public static class DistributionLinkBuilder
{
    public static string Build(string siteBaseUrl, string path, string channelName, string postType)
    {
        ArgumentException.ThrowIfNullOrEmpty(siteBaseUrl);
        ArgumentException.ThrowIfNullOrEmpty(path);
        ArgumentException.ThrowIfNullOrEmpty(channelName);
        return $"{siteBaseUrl.TrimEnd('/')}{path}?utm_source={ToHyphenated(channelName)}&utm_medium=auto-post&utm_campaign={ToHyphenated(postType)}";
    }

    /// <summary><c>TopMovers</c> becomes <c>top-movers</c>.</summary>
    private static string ToHyphenated(string name)
    {
        var text = new StringBuilder(name.Length + 4);
        foreach (var character in name)
        {
            if (char.IsUpper(character) && text.Length > 0)
            {
                text.Append('-');
            }

            text.Append(char.ToLowerInvariant(character));
        }

        return text.ToString();
    }
}
