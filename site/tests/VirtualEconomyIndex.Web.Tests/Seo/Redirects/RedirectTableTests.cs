using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Web.Seo.Redirects;

namespace VirtualEconomyIndex.Web.Tests.Seo.Redirects;

public sealed class RedirectTableTests
{
    [Fact]
    public void A_known_path_is_found_and_an_unknown_path_is_not()
    {
        var query = new FakeRedirectsQuery();
        query.AddMoved("/cs2/items/a/", "/cs2/items/b/");
        query.AddGone("/cs2/items/removed/");
        var table = RedirectTableFactory.Create(query, new FakeTimeProvider());

        Assert.True(table.TryGet("/cs2/items/a/", out var moved));
        Assert.Equal(new RedirectEntry("/cs2/items/b/", 301), moved);
        Assert.True(table.TryGet("/cs2/items/removed/", out var gone));
        Assert.Equal(new RedirectEntry(null, 410), gone);
        Assert.False(table.TryGet("/cs2/items/unknown/", out _));
    }

    [Fact]
    public void The_lookup_is_case_sensitive()
    {
        var query = new FakeRedirectsQuery();
        query.AddMoved("/cs2/items/a/", "/cs2/items/b/");
        var table = RedirectTableFactory.Create(query, new FakeTimeProvider());

        Assert.False(table.TryGet("/CS2/items/a/", out _));
    }

    [Fact]
    public void The_default_cache_age_is_300_seconds()
    {
        Assert.Equal(300, new RedirectsOptions().CacheSeconds);
    }

    [Fact]
    public void The_table_is_read_again_only_after_the_configured_age()
    {
        var query = new FakeRedirectsQuery();
        query.AddMoved("/a/", "/b/");
        var timeProvider = new FakeTimeProvider();
        var table = RedirectTableFactory.Create(query, timeProvider);

        Assert.True(table.TryGet("/a/", out _));
        query.AddMoved("/c/", "/d/");

        timeProvider.Advance(TimeSpan.FromSeconds(299));
        Assert.False(table.TryGet("/c/", out _));
        Assert.Equal(1, query.CallCount);

        timeProvider.Advance(TimeSpan.FromSeconds(1));
        Assert.True(table.TryGet("/c/", out var entry));
        Assert.Equal("/d/", entry.ToPath);
        Assert.Equal(2, query.CallCount);
    }

    [Fact]
    public void A_chain_is_resolved_to_the_final_path_and_logged()
    {
        var query = new FakeRedirectsQuery();
        query.AddMoved("/a/", "/b/");
        query.AddMoved("/b/", "/c/");
        var logger = new CapturingLogger<RedirectTable>();
        var table = RedirectTableFactory.Create(query, new FakeTimeProvider(), logger);

        Assert.True(table.TryGet("/a/", out var first));
        Assert.Equal("/c/", first.ToPath);
        Assert.True(table.TryGet("/b/", out var second));
        Assert.Equal("/c/", second.ToPath);
        var warning = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Warning, warning.Level);
        Assert.Contains("/a/", warning.Message, StringComparison.Ordinal);
        Assert.Contains("/b/", warning.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_chain_that_ends_in_a_gone_rule_is_answered_gone()
    {
        var query = new FakeRedirectsQuery();
        query.AddMoved("/a/", "/b/");
        query.AddGone("/b/");
        var table = RedirectTableFactory.Create(query, new FakeTimeProvider());

        Assert.True(table.TryGet("/a/", out var entry));
        Assert.Equal(new RedirectEntry(null, 410), entry);
    }

    [Fact]
    public void A_loop_is_dropped_and_logged()
    {
        var query = new FakeRedirectsQuery();
        query.AddMoved("/a/", "/b/");
        query.AddMoved("/b/", "/a/");
        query.AddMoved("/x/", "/y/");
        var logger = new CapturingLogger<RedirectTable>();
        var table = RedirectTableFactory.Create(query, new FakeTimeProvider(), logger);

        Assert.False(table.TryGet("/a/", out _));
        Assert.False(table.TryGet("/b/", out _));
        Assert.True(table.TryGet("/x/", out _));
        Assert.Equal(2, logger.Entries.Count(entry => entry.Level == LogLevel.Warning && entry.Message.Contains("dropped", StringComparison.Ordinal)));
    }

    [Fact]
    public void A_chain_longer_than_five_steps_is_dropped()
    {
        var query = new FakeRedirectsQuery();
        for (var step = 0; step < 6; step++)
        {
            query.AddMoved($"/p{step}/", $"/p{step + 1}/");
        }

        var table = RedirectTableFactory.Create(query, new FakeTimeProvider());

        Assert.False(table.TryGet("/p0/", out _));
        Assert.True(table.TryGet("/p1/", out var entry));
        Assert.Equal("/p6/", entry.ToPath);
    }

    [Fact]
    public void A_failed_read_keeps_the_previous_table()
    {
        var query = new FakeRedirectsQuery();
        query.AddMoved("/a/", "/b/");
        var timeProvider = new FakeTimeProvider();
        var logger = new CapturingLogger<RedirectTable>();
        var table = RedirectTableFactory.Create(query, timeProvider, logger);
        Assert.True(table.TryGet("/a/", out _));

        query.Fails = true;
        timeProvider.Advance(TimeSpan.FromSeconds(300));

        Assert.True(table.TryGet("/a/", out _));
        Assert.Contains(logger.Entries, entry => entry.Level == LogLevel.Warning);
    }

    [Fact]
    public void Before_the_first_successful_read_no_path_is_found()
    {
        var query = new FakeRedirectsQuery { Fails = true };
        var table = RedirectTableFactory.Create(query, new FakeTimeProvider());

        Assert.False(table.TryGet("/a/", out _));
    }
}
