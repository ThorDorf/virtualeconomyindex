namespace VirtualEconomyIndex.Web.Tests.Seo.CrawlTest;

/// <summary>One broken line of the definition of done: the page, the name of the check and what was found.</summary>
public sealed record CrawlFailure(string Path, string Rule, string Detail)
{
    public override string ToString() => $"{Path}: {Rule}: {Detail}";
}
