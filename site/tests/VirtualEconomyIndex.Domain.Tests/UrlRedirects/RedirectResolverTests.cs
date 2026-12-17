using VirtualEconomyIndex.Domain.UrlRedirects;

namespace VirtualEconomyIndex.Domain.Tests.UrlRedirects;

public sealed class RedirectResolverTests
{
    private static Dictionary<string, RedirectRule> Rules(params RedirectRule[] rules) =>
        rules.ToDictionary(rule => rule.FromPath, StringComparer.Ordinal);

    [Fact]
    public void A_direct_301_answers_with_its_target()
    {
        var rules = Rules(new RedirectRule("/a/", "/b/", 301));

        var resolution = RedirectResolver.Resolve(rules, "/a/");

        Assert.Equal(new RedirectResolution(301, "/b/"), resolution);
    }

    [Fact]
    public void A_chain_of_two_gives_one_301_to_the_end()
    {
        var rules = Rules(new RedirectRule("/a/", "/b/", 301), new RedirectRule("/b/", "/c/", 301));

        Assert.Equal(new RedirectResolution(301, "/c/"), RedirectResolver.Resolve(rules, "/a/"));
    }

    [Fact]
    public void A_chain_ending_in_410_gives_410_without_target()
    {
        var rules = Rules(new RedirectRule("/a/", "/b/", 301), new RedirectRule("/b/", null, 410));

        Assert.Equal(new RedirectResolution(410, null), RedirectResolver.Resolve(rules, "/a/"));
    }

    [Fact]
    public void A_direct_410_gives_410()
    {
        var rules = Rules(new RedirectRule("/a/", null, 410));

        Assert.Equal(new RedirectResolution(410, null), RedirectResolver.Resolve(rules, "/a/"));
    }

    [Fact]
    public void A_loop_gives_null()
    {
        var rules = Rules(new RedirectRule("/a/", "/b/", 301), new RedirectRule("/b/", "/a/", 301));

        Assert.Null(RedirectResolver.Resolve(rules, "/a/"));
    }

    [Fact]
    public void A_rule_pointing_at_itself_gives_null()
    {
        var rules = Rules(new RedirectRule("/a/", "/a/", 301));

        Assert.Null(RedirectResolver.Resolve(rules, "/a/"));
    }

    [Fact]
    public void An_unknown_path_gives_null()
    {
        var rules = Rules(new RedirectRule("/a/", "/b/", 301));

        Assert.Null(RedirectResolver.Resolve(rules, "/unknown/"));
    }

    [Fact]
    public void A_chain_of_five_rules_is_followed()
    {
        var rules = Rules(
            new RedirectRule("/p1/", "/p2/", 301),
            new RedirectRule("/p2/", "/p3/", 301),
            new RedirectRule("/p3/", "/p4/", 301),
            new RedirectRule("/p4/", "/p5/", 301),
            new RedirectRule("/p5/", "/p6/", 301));

        Assert.Equal(new RedirectResolution(301, "/p6/"), RedirectResolver.Resolve(rules, "/p1/"));
    }

    [Fact]
    public void A_chain_of_six_rules_gives_null()
    {
        var rules = Rules(
            new RedirectRule("/p1/", "/p2/", 301),
            new RedirectRule("/p2/", "/p3/", 301),
            new RedirectRule("/p3/", "/p4/", 301),
            new RedirectRule("/p4/", "/p5/", 301),
            new RedirectRule("/p5/", "/p6/", 301),
            new RedirectRule("/p6/", "/p7/", 301));

        Assert.Null(RedirectResolver.Resolve(rules, "/p1/"));
    }

    [Fact]
    public void Paths_are_compared_ordinally()
    {
        var rules = Rules(new RedirectRule("/a/", "/b/", 301));

        Assert.Null(RedirectResolver.Resolve(rules, "/A/"));
    }

    [Fact]
    public void A_301_without_target_gives_null()
    {
        var rules = Rules(new RedirectRule("/a/", null, 301));

        Assert.Null(RedirectResolver.Resolve(rules, "/a/"));
    }
}
