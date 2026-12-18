using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;

namespace VirtualEconomyIndex.Ingestion.GameUpdates;

/// <summary>
/// Reads one Steam news response (<c>appnews.newsitems</c>). Only items whose feed name is an official feed name are
/// returned. A malformed item is skipped and counted, never thrown. A response without <c>appnews.newsitems</c> is
/// malformed as a whole and throws <see cref="InvalidDataException"/>, so the job records a failure.
/// </summary>
public static class SteamNewsFeedResponseParser
{
    public static async Task<SteamNewsFeedParseResult> ParseAsync(
        Stream content,
        IReadOnlyCollection<string> officialFeedNames,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(officialFeedNames);

        using JsonDocument document = await JsonDocument.ParseAsync(content, cancellationToken: cancellationToken);
        if (!document.RootElement.TryGetProperty("appnews", out JsonElement appNews)
            || appNews.ValueKind != JsonValueKind.Object
            || !appNews.TryGetProperty("newsitems", out JsonElement newsItems)
            || newsItems.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidDataException("The Steam news response has no appnews.newsitems array.");
        }

        List<GameNewsPost> posts = [];
        int skippedCount = 0;
        foreach (JsonElement item in newsItems.EnumerateArray())
        {
            if (!TryReadItem(item, out GameNewsPost? post))
            {
                skippedCount++;
                continue;
            }

            if (officialFeedNames.Contains(post.FeedName, StringComparer.Ordinal))
            {
                posts.Add(post);
            }
        }

        return new SteamNewsFeedParseResult(posts, skippedCount);
    }

    private static bool TryReadItem(JsonElement item, [NotNullWhen(true)] out GameNewsPost? post)
    {
        post = null;
        if (item.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        if (!TryReadIdentifier(item, "gid", out string? sourceKey)
            || !TryReadString(item, "title", out string? title)
            || !TryReadString(item, "url", out string? url)
            || !Uri.TryCreate(url, UriKind.Absolute, out Uri? uri)
            || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp)
            || !TryReadString(item, "feedname", out string? feedName)
            || !TryReadUnixSeconds(item, "date", out DateTime publishedAtUtc))
        {
            return false;
        }

        post = new GameNewsPost(sourceKey, title, url, publishedAtUtc, feedName);
        return true;
    }

    private static bool TryReadIdentifier(JsonElement item, string propertyName, [NotNullWhen(true)] out string? value)
    {
        value = null;
        if (!item.TryGetProperty(propertyName, out JsonElement property))
        {
            return false;
        }

        switch (property.ValueKind)
        {
            case JsonValueKind.String:
                value = property.GetString();
                break;
            case JsonValueKind.Number when property.TryGetInt64(out long number):
                value = number.ToString(CultureInfo.InvariantCulture);
                break;
        }

        return !string.IsNullOrWhiteSpace(value);
    }

    private static bool TryReadString(JsonElement item, string propertyName, [NotNullWhen(true)] out string? value)
    {
        value = null;
        if (!item.TryGetProperty(propertyName, out JsonElement property) || property.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        value = property.GetString();
        return !string.IsNullOrWhiteSpace(value);
    }

    private static bool TryReadUnixSeconds(JsonElement item, string propertyName, out DateTime utcTime)
    {
        utcTime = default;
        if (!item.TryGetProperty(propertyName, out JsonElement property)
            || property.ValueKind != JsonValueKind.Number
            || !property.TryGetInt64(out long seconds))
        {
            return false;
        }

        try
        {
            utcTime = DateTimeOffset.FromUnixTimeSeconds(seconds).UtcDateTime;
            return true;
        }
        catch (ArgumentOutOfRangeException)
        {
            return false;
        }
    }
}
