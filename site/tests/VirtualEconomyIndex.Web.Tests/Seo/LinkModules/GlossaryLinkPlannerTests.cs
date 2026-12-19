using VirtualEconomyIndex.Web.Seo.LinkModules;

namespace VirtualEconomyIndex.Web.Tests.Seo.LinkModules;

public sealed class GlossaryLinkPlannerTests
{
    private static GlossaryLinkPlanner Planner() => new(LinkModuleTestSupport.Wrap(LinkModuleTestSupport.Options()));

    [Fact]
    public void Links_the_first_occurrence_of_each_term_once_case_insensitively()
    {
        const string text = "A Float value matters. The float value is shown.";
        IReadOnlyList<GlossaryLinkMatch> matches = Planner().Plan(text, [new GlossaryTermLink("float value", "/glossary/float-value/")], "/learn/x/");

        GlossaryLinkMatch match = Assert.Single(matches);
        Assert.Equal(2, match.Start);
        Assert.Equal("float value".Length, match.Length);
        Assert.Equal("/glossary/float-value/", match.Path);
    }

    [Fact]
    public void Matches_whole_words_only()
    {
        IReadOnlyList<GlossaryLinkMatch> matches = Planner().Plan("Floating prices", [new GlossaryTermLink("float", "/glossary/float/")], "/learn/x/");

        Assert.Empty(matches);
    }

    [Fact]
    public void Prefers_the_longest_term_and_never_overlaps()
    {
        IReadOnlyList<GlossaryLinkMatch> matches = Planner().Plan(
            "The float value is low.",
            [new GlossaryTermLink("float", "/glossary/float/"), new GlossaryTermLink("float value", "/glossary/float-value/")],
            "/learn/x/");

        GlossaryLinkMatch match = Assert.Single(matches);
        Assert.Equal("/glossary/float-value/", match.Path);
    }

    [Fact]
    public void Stops_at_the_page_limit_and_orders_by_start()
    {
        string[] names = ["alpha", "bravo", "charlie", "delta", "echo", "foxtrot", "golf"];
        string text = string.Join(' ', names.Reverse());
        List<GlossaryTermLink> terms = names.Select(name => new GlossaryTermLink(name, "/glossary/" + name + "/")).ToList();

        IReadOnlyList<GlossaryLinkMatch> matches = Planner().Plan(text, terms, "/learn/x/");

        Assert.Equal(5, matches.Count);
        Assert.Equal(matches.OrderBy(match => match.Start).Select(match => match.Start), matches.Select(match => match.Start));
    }

    [Fact]
    public void Skips_the_term_whose_path_is_the_current_path()
    {
        IReadOnlyList<GlossaryLinkMatch> matches = Planner().Plan(
            "Float and wear",
            [new GlossaryTermLink("float", "/glossary/float/"), new GlossaryTermLink("wear", "/glossary/wear/")],
            "/glossary/float/");

        GlossaryLinkMatch match = Assert.Single(matches);
        Assert.Equal("/glossary/wear/", match.Path);
    }
}
