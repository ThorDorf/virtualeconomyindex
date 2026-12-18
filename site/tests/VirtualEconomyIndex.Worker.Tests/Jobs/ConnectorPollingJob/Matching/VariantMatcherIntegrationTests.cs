using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Matching;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ConnectorPollingJob.Matching;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class VariantMatcherIntegrationTests : IAsyncLifetime
{
    private const string RedlineName = "AK-47 | Redline (Field-Tested)";

    private readonly DatabaseFixture fixture;

    public VariantMatcherIntegrationTests(DatabaseFixture fixture) => this.fixture = fixture;

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public async Task Sample_data_set_matches_by_name_and_runs_exactly_two_statements()
    {
        await using var provider = CreateProvider();
        var (gameIdentifier, marketplaceIdentifier) = await ReadIdentifiersAsync(provider);
        using var matcherScope = provider.CreateScope();
        var matcher = matcherScope.ServiceProvider.GetRequiredService<IVariantMatcher>();
        fixture.StatementCounter.Reset();

        var index = await matcher.LoadAsync(gameIdentifier, marketplaceIdentifier, CancellationToken.None);

        Assert.Equal(2, fixture.StatementCounter.Count);
        Assert.True(index.MarketHashNameCount > 0);
        Assert.True(index.TryMatch(RedlineName, null, out var variantIdentifier));
        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();
        var expected = await context.Set<ItemVariant>().SingleAsync(variant => variant.MarketHashName == RedlineName);
        Assert.Equal(expected.Identifier, variantIdentifier);
        Assert.False(index.TryMatch(RedlineName.ToUpperInvariant(), null, out _));
        Assert.False(index.TryMatch("Not In The Catalogue", null, out _));
    }

    [Fact]
    public async Task Mapping_of_the_marketplace_matches_by_external_identifier_and_nothing_is_inserted()
    {
        await using var provider = CreateProvider();
        var (gameIdentifier, marketplaceIdentifier) = await ReadIdentifiersAsync(provider);
        int variantIdentifier;
        int variantCountBefore;
        using (var writeScope = provider.CreateScope())
        {
            var context = writeScope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();
            variantIdentifier = await context.Set<ItemVariant>()
                .Where(variant => variant.MarketHashName == RedlineName)
                .Select(variant => variant.Identifier)
                .SingleAsync();
            variantCountBefore = await context.Set<ItemVariant>().CountAsync();
            context.Set<MarketplaceVariantMapping>().Add(new MarketplaceVariantMapping
            {
                MarketplaceIdentifier = marketplaceIdentifier,
                ExternalItemIdentifier = "external-redline",
                VariantIdentifier = variantIdentifier,
            });
            await context.SaveChangesAsync();
        }

        using var matcherScope = provider.CreateScope();
        var index = await matcherScope.ServiceProvider.GetRequiredService<IVariantMatcher>().LoadAsync(gameIdentifier, marketplaceIdentifier, CancellationToken.None);

        Assert.True(index.TryMatch("Name the marketplace spells differently", "external-redline", out var matchedIdentifier));
        Assert.Equal(variantIdentifier, matchedIdentifier);
        Assert.Equal(1, index.ExternalIdentifierCount);
        using var verificationScope = provider.CreateScope();
        var verification = verificationScope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();
        Assert.Equal(variantCountBefore, await verification.Set<ItemVariant>().CountAsync());
    }

    private ServiceProvider CreateProvider() =>
        fixture.CreateServiceProvider(services => services.AddVariantMatching(fixture.SampleConfiguration));

    private static async Task<(short GameIdentifier, short MarketplaceIdentifier)> ReadIdentifiersAsync(ServiceProvider provider)
    {
        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();
        var gameIdentifier = await context.Set<ItemVariant>()
            .Where(variant => variant.MarketHashName == RedlineName)
            .Select(variant => variant.GameIdentifier)
            .SingleAsync();
        var marketplaceIdentifier = await context.Set<VirtualEconomyIndex.Domain.Pricing.Marketplace>()
            .OrderBy(marketplace => marketplace.Identifier)
            .Select(marketplace => marketplace.Identifier)
            .FirstAsync();
        return (gameIdentifier, marketplaceIdentifier);
    }
}
