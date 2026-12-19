namespace VirtualEconomyIndex.Web.Features.Content.Markdown;

/// <summary>Reading time shown in the article layout.</summary>
public static class ReadingTime
{
    /// <summary>Words read per minute; the value fixed by task WEB-002.</summary>
    public const int WordsPerMinute = 200;

    /// <summary>The word count divided by <see cref="WordsPerMinute"/>, rounded up, at least 1.</summary>
    public static int Minutes(int wordCount)
    {
        var minutes = (Math.Max(wordCount, 0) + WordsPerMinute - 1) / WordsPerMinute;
        return Math.Max(minutes, 1);
    }
}
