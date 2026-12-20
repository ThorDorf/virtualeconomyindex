namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>Static sample author data for the author box style guide examples. The author is a placeholder, not a real person.</summary>
public static class AuthorBoxFixtures
{
    /// <summary>A neutral grey round portrait, inline so the style guide needs no image file.</summary>
    public const string PortraitUrl =
        "data:image/svg+xml;utf8,<svg xmlns='http://www.w3.org/2000/svg' width='64' height='64' viewBox='0 0 64 64'><rect width='64' height='64' fill='%23888888'/></svg>";

    public const string Name = "Alex Example";

    public const string Role = "Market analyst";

    public const string Biography =
        "Alex Example writes about price movements in Counter-Strike 2 and how the market reacts to game updates. "
        + "Every article is checked against the recorded price history before it is published.";

    public const string LongBiography =
        "Alex Example has followed virtual item markets since the early days of trading cards and in-game inventories, "
        + "and writes the methodology notes behind every index on this site. Articles explain which observations were used, "
        + "how outliers were removed and what the data cannot show. Questions about a figure can be sent through the contact "
        + "page, and corrections are published with a dated note at the foot of the article.";

    public const string ProfileUrl = "/authors/alex-example/";
}
