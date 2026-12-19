using Microsoft.Extensions.Logging;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Seo.LinkModules;

namespace VirtualEconomyIndex.Web.Tests.Seo.LinkModules;

public sealed class LinkModuleBuilderTests
{
    private static LinkCandidate Candidate(string name, IndexState state = IndexState.Indexable)
        => new(name, "/cs2/" + name.ToLowerInvariant().Replace(' ', '-') + "/", state);

    [Fact]
    public void Drops_hidden_candidates()
    {
        LinkModule? module = LinkModuleTestSupport.Builder(LinkModuleTestSupport.Options())
            .Build("Item", "SameCollection", "/cs2/current/", [Candidate("Alpha"), Candidate("Beta", IndexState.Hidden), Candidate("Gamma"), Candidate("Delta", IndexState.NoIndex)]);

        Assert.NotNull(module);
        Assert.Equal(["Alpha", "Gamma", "Delta"], module.Entries.Select(entry => entry.Text));
    }

    [Fact]
    public void Drops_the_current_path_query_strings_and_repeated_paths()
    {
        LinkModule? module = LinkModuleTestSupport.Builder(LinkModuleTestSupport.Options()).Build(
            "Item",
            "SameCollection",
            "/cs2/current/",
            [
                new LinkCandidate("Current", "/cs2/current/", IndexState.Indexable),
                new LinkCandidate("Sorted", "/cs2/list/?sort=price", IndexState.Indexable),
                Candidate("Alpha"),
                new LinkCandidate("Alpha again", "/cs2/alpha/", IndexState.Indexable),
                Candidate("Beta"),
            ]);

        Assert.NotNull(module);
        Assert.Equal(["Alpha", "Beta"], module.Entries.Select(entry => entry.Text));
    }

    [Fact]
    public void Drops_refused_anchor_text_and_logs_an_error_with_the_path()
    {
        CapturingLinkLogger<LinkModuleBuilder> logger = new();
        LinkModule? module = LinkModuleTestSupport.Builder(LinkModuleTestSupport.Options(), logger)
            .Build("Item", "SameCollection", "/cs2/current/", [new LinkCandidate("click here", "/cs2/bad/", IndexState.Indexable), Candidate("Alpha"), Candidate("Beta")]);

        Assert.NotNull(module);
        Assert.Equal(2, module.Entries.Count);
        (LogLevel level, string message) = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Error, level);
        Assert.Contains("/cs2/bad/", message, StringComparison.Ordinal);
    }

    [Fact]
    public void Cuts_to_the_configured_maximum_in_input_order()
    {
        LinkModule? module = LinkModuleTestSupport.Builder(LinkModuleTestSupport.Options())
            .Build("Item", "SameCollection", "/cs2/current/", [Candidate("One"), Candidate("Two"), Candidate("Three"), Candidate("Four"), Candidate("Five")]);

        Assert.NotNull(module);
        Assert.Equal("SameCollection", module.Name);
        Assert.Equal(["One", "Two", "Three"], module.Entries.Select(entry => entry.Text));
    }

    [Fact]
    public void Returns_null_when_fewer_than_the_minimum_remain()
    {
        LinkModule? module = LinkModuleTestSupport.Builder(LinkModuleTestSupport.Options())
            .Build("Item", "SameCollection", "/cs2/current/", [Candidate("One"), Candidate("Two", IndexState.Hidden)]);

        Assert.Null(module);
    }

    [Fact]
    public void Keeps_every_entry_of_a_module_without_a_maximum()
    {
        List<LinkCandidate> candidates = Enumerable.Range(0, 200).Select(index => new LinkCandidate("Item " + index, "/cs2/item-" + index + "/", IndexState.Indexable)).ToList();

        LinkModule? module = LinkModuleTestSupport.Builder(LinkModuleTestSupport.Options())
            .Build("Item", "Variants", "/cs2/current/", candidates);

        Assert.NotNull(module);
        Assert.Equal(200, module.Entries.Count);
    }
}
