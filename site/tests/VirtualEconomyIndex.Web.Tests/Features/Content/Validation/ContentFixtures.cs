namespace VirtualEconomyIndex.Web.Tests.Features.Content.Validation;

/// <summary>Small content files written into temporary folders by the content validation tests.</summary>
internal static class ContentFixtures
{
    private const string ValidDescription =
        "A description that is long enough for the search result snippet, written as two plain sentences. It stays inside the limits.";

    public static string Author(string slug) =>
        $"---\ntitle: Author {slug}\nslug: {slug}\ndescription: {ValidDescription}\ntype: author\nstatus: draft\ngame: all\n---\nBody text.\n";

    /// <summary>A published glossary term that is valid for the front matter validator.</summary>
    public static string PublishedGlossaryTerm(string slug, string author = "founder", string reviewer = "founder") =>
        $"---\nterm: Term {slug}\nslug: {slug}\ndescription: {ValidDescription}\ntype: glossary\nstatus: published\ngame: cs2\nauthor: {author}\nreviewer: {reviewer}\nreviewed: 2026-12-01\npublished: 2026-12-01\nshort-definition: A short definition of the term.\ntitle: Term {slug}\n---\nBody text.\n";

    /// <summary>A published article whose front matter lists the given related slugs and whose body is <paramref name="body"/>.</summary>
    public static string PublishedArticle(string slug, string relatedLines, string body) =>
        $"---\ntitle: Article {slug}\nslug: {slug}\ndescription: {ValidDescription}\ntype: article\nstatus: published\ngame: cs2\nauthor: founder\nreviewer: founder\nreviewed: 2026-12-01\npublished: 2026-12-01\n{relatedLines}\n---\n{body}\n";
}
