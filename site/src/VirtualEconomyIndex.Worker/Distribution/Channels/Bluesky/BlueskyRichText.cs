using System.Text;
using System.Text.RegularExpressions;

namespace VirtualEconomyIndex.Worker.Distribution.Channels.Bluesky;

/// <summary>A text with its clickable parts. Bluesky counts positions in UTF-8 bytes, not in characters.</summary>
internal sealed partial record BlueskyRichText(string Text, IReadOnlyList<BlueskyFacet> Facets)
{
    /// <summary>The text, then the address without its tags as a link; the hashtags in the text become clickable too.</summary>
    public static BlueskyRichText Create(string text, string targetUrl)
    {
        var address = new Uri(targetUrl);
        var shownAddress = address.Host + address.AbsolutePath.TrimEnd('/');
        var facets = Hashtag().Matches(text)
            .Select(match => FacetOf(text, match.Index, match.Value, new BlueskyFacetFeature("app.bsky.richtext.facet#tag", Tag: match.Value[1..])))
            .ToList();
        var whole = $"{text}\n\n{shownAddress}";
        facets.Add(FacetOf(whole, whole.Length - shownAddress.Length, shownAddress, new BlueskyFacetFeature("app.bsky.richtext.facet#link", Uri: targetUrl)));
        return new BlueskyRichText(whole, facets);
    }

    private static BlueskyFacet FacetOf(string text, int start, string part, BlueskyFacetFeature feature)
    {
        var byteStart = Encoding.UTF8.GetByteCount(text.AsSpan(0, start));
        return new BlueskyFacet(new BlueskyByteSlice(byteStart, byteStart + Encoding.UTF8.GetByteCount(part)), [feature]);
    }

    [GeneratedRegex(@"(?<=^|\s)#[A-Za-z][A-Za-z0-9]*", RegexOptions.CultureInvariant)]
    private static partial Regex Hashtag();
}
