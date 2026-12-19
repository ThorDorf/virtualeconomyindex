using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries.Site;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Domain.UrlRedirects;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Site;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class RedirectsQueryTests
{
    private const string WellKnownFromPath = "/cs2/items/ak-47-red-line/";
    private const string WellKnownToPath = "/cs2/items/ak-47-redline/";

    private readonly DatabaseFixture fixture;

    public RedirectsQueryTests(DatabaseFixture fixture)
    {
        this.fixture = fixture;
    }

    [Fact]
    public async Task WellKnownRedirectIsPresentWithStatus301()
    {
        await using var provider = CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var query = scope.ServiceProvider.GetRequiredService<IRedirectsQuery>();

        var result = await query.GetAsync(CancellationToken.None);

        Assert.True(result.RulesByFromPath.TryGetValue(WellKnownFromPath, out var rule));
        Assert.Equal(WellKnownFromPath, rule.FromPath);
        Assert.Equal(WellKnownToPath, rule.ToPath);
        Assert.Equal((short)301, rule.StatusCode);
    }

    [Fact]
    public async Task ResolverGivesTheTargetOfTheWellKnownRedirect()
    {
        await using var provider = CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var query = scope.ServiceProvider.GetRequiredService<IRedirectsQuery>();

        var result = await query.GetAsync(CancellationToken.None);
        var resolution = RedirectResolver.Resolve(result.RulesByFromPath, WellKnownFromPath);

        Assert.NotNull(resolution);
        Assert.Equal(new RedirectResolution(301, WellKnownToPath), resolution);
    }

    [Fact]
    public async Task LookupIsCaseSensitive()
    {
        await using var provider = CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var query = scope.ServiceProvider.GetRequiredService<IRedirectsQuery>();

        var result = await query.GetAsync(CancellationToken.None);

        Assert.False(result.RulesByFromPath.ContainsKey("/CS2/ITEMS/AK-47-RED-LINE/"));
        Assert.Null(RedirectResolver.Resolve(result.RulesByFromPath, "/CS2/ITEMS/AK-47-RED-LINE/"));
    }

    [Fact]
    public async Task GoneRowHasNullTargetAndResolvesTo410()
    {
        const string goneFromPath = "/cs2/items/discontinued-example/";
        try
        {
            await using var writerProvider = CreateProvider();
            await using var writerScope = writerProvider.CreateAsyncScope();
            var context = writerScope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();
            context.Set<UrlRedirect>().Add(new UrlRedirect
            {
                CreatedAtUtc = DatabaseFixture.SampleNowUtc,
                FromPath = goneFromPath,
                ToPath = null,
                StatusCode = 410,
                Reason = "Test: discontinued item",
            });
            await context.SaveChangesAsync();

            await using var readerProvider = CreateProvider();
            await using var readerScope = readerProvider.CreateAsyncScope();
            var query = readerScope.ServiceProvider.GetRequiredService<IRedirectsQuery>();

            var result = await query.GetAsync(CancellationToken.None);

            Assert.True(result.RulesByFromPath.TryGetValue(goneFromPath, out var rule));
            Assert.Null(rule.ToPath);
            Assert.Equal((short)410, rule.StatusCode);
            Assert.Equal(new RedirectResolution(410, null), RedirectResolver.Resolve(result.RulesByFromPath, goneFromPath));
        }
        finally
        {
            await fixture.ResetAsync();
        }
    }

    [Fact]
    public async Task UsesAtMostOneStatement()
    {
        await using var provider = CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var query = scope.ServiceProvider.GetRequiredService<IRedirectsQuery>();
        fixture.StatementCounter.Reset();

        await query.GetAsync(CancellationToken.None);

        Assert.True(fixture.StatementCounter.Count <= 1, $"Expected at most 1 statement, ran {fixture.StatementCounter.Count}.");
    }

    private ServiceProvider CreateProvider()
    {
        return fixture.CreateServiceProvider(services => services.AddRedirectsQuery(fixture.SampleConfiguration));
    }
}
