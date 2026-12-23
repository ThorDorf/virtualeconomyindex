using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Data.Queries.Site;
using VirtualEconomyIndex.Web.Features.ServedLinks;

namespace VirtualEconomyIndex.Web.Tests.Features.ServedLinks;

public sealed class ServedPagesTests
{
    private readonly FakeTimeProvider clock = new();

    private readonly FakeQuery query = new("/cs2/items/served/", "/cs2/cases/kilowatt-case/", "/indexes/cs2-100/");

    [Theory]
    [InlineData("/cs2/items/served/", "/cs2/items/served/")]
    [InlineData("/cs2/items/not-served/", null)]
    [InlineData("/cs2/items/kilowatt-case/", "/cs2/cases/kilowatt-case/")]
    [InlineData("/cs2/collections/not-served/", null)]
    [InlineData("/indexes/cs2-100/", "/indexes/cs2-100/")]
    [InlineData("/indexes/not-served/", null)]
    [InlineData("/cs2/items/not-served/field-tested/", "/cs2/items/not-served/field-tested/")]
    [InlineData("/cs2/collections/", "/cs2/collections/")]
    [InlineData("https://example.com/cs2/items/not-served/", "https://example.com/cs2/items/not-served/")]
    [InlineData("#chart", "#chart")]
    public async Task It_keeps_served_links_and_other_links_and_names_the_case_page_of_a_case(string path, string? expected)
    {
        using var pages = Create();

        Assert.Equal(expected, await pages.ResolveAsync(path, CancellationToken.None));
    }

    [Fact]
    public async Task It_reads_once_per_cache_duration()
    {
        using var pages = Create();
        await pages.ResolveAsync("/cs2/items/new/", CancellationToken.None);
        query.Paths = ["/cs2/items/new/"];

        Assert.Null(await pages.ResolveAsync("/cs2/items/new/", CancellationToken.None));
        clock.Advance(TimeSpan.FromSeconds(60));
        Assert.Equal("/cs2/items/new/", await pages.ResolveAsync("/cs2/items/new/", CancellationToken.None));
        Assert.Equal(2, query.ReadCount);
    }

    [Fact]
    public async Task While_one_page_reads_the_new_set_the_others_use_the_old_one()
    {
        using var pages = Create();
        await pages.ResolveAsync("/cs2/items/served/", CancellationToken.None);
        clock.Advance(TimeSpan.FromSeconds(60));
        query.Paths = ["/cs2/items/new/"];
        query.Gate = new TaskCompletionSource();

        var reader = pages.ResolveAsync("/cs2/items/new/", CancellationToken.None);
        Assert.Equal("/cs2/items/served/", await pages.ResolveAsync("/cs2/items/served/", CancellationToken.None));
        Assert.False(reader.IsCompleted);

        query.Gate.SetResult();
        Assert.Equal("/cs2/items/new/", await reader);
        Assert.Equal(2, query.ReadCount);
    }

    [Fact]
    public async Task A_failed_read_keeps_every_link_and_then_the_last_known_pages()
    {
        using var pages = Create();
        query.Fails = true;
        Assert.Equal("/cs2/items/unknown/", await pages.ResolveAsync("/cs2/items/unknown/", CancellationToken.None));

        query.Fails = false;
        clock.Advance(TimeSpan.FromSeconds(60));
        Assert.Null(await pages.ResolveAsync("/cs2/items/unknown/", CancellationToken.None));

        query.Fails = true;
        clock.Advance(TimeSpan.FromSeconds(60));
        Assert.Null(await pages.ResolveAsync("/cs2/items/unknown/", CancellationToken.None));
    }

    private ServedPages Create()
    {
        var services = new ServiceCollection().AddSingleton<IServedPathsQuery>(query).BuildServiceProvider();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Caching:Policies:ItemList:DurationSeconds"] = "60" })
            .Build();
        return new ServedPages(services.GetRequiredService<IServiceScopeFactory>(), clock, configuration, NullLogger<ServedPages>.Instance);
    }

    private sealed class FakeQuery(params string[] paths) : IServedPathsQuery
    {
        public IReadOnlyList<string> Paths { get; set; } = paths;

        public bool Fails { get; set; }

        public TaskCompletionSource? Gate { get; set; }

        public int ReadCount { get; private set; }

        public async Task<IReadOnlyList<string>> GetAsync(CancellationToken cancellationToken)
        {
            ReadCount++;
            if (Gate is not null)
            {
                await Gate.Task;
            }

            return Fails ? throw new InvalidOperationException("No database.") : Paths;
        }
    }
}
