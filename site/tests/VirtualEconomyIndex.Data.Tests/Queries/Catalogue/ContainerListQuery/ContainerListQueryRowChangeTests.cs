using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Catalogue;

/// <summary>Tests that change rows. Each test reloads the sample data in its <c>finally</c> block.</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ContainerListQueryRowChangeTests
{
    private readonly DatabaseFixture fixture;

    public ContainerListQueryRowChangeTests(DatabaseFixture fixture)
    {
        this.fixture = fixture;
    }

    [Fact]
    public async Task ContainerWithoutValuationHasNullValuationAndComesLastByReturnRatio()
    {
        try
        {
            await using var provider = fixture.CreateServiceProvider(services => services.AddContainerListQuery(fixture.SampleConfiguration));
            await using var scope = provider.CreateAsyncScope();
            var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();
            await context.Database.ExecuteSqlRawAsync(
                "DELETE FROM container_valuation_daily WHERE container_identifier = (SELECT c.identifier FROM containers c JOIN items i ON i.identifier = c.item_identifier WHERE i.slug = 'kilowatt-case')");

            var list = await scope.ServiceProvider.GetRequiredService<IContainerListQuery>()
                .GetAsync("cs2", ContainerListSort.ReturnRatioDescending, new PagedRequest(1, 50), CancellationToken.None);

            Assert.NotNull(list);
            Assert.Equal(3, list.Containers.Count);
            var last = list.Containers[^1];
            Assert.Equal("kilowatt-case", last.Slug);
            Assert.Null(last.ExpectedValue);
            Assert.Null(last.OpeningCost);
            Assert.Null(last.ReturnRatio);
            Assert.Null(last.ValuationDate);
            Assert.NotNull(last.ReferencePrice);
            Assert.All(list.Containers.Take(2), container => Assert.NotNull(container.ReturnRatio));
        }
        finally
        {
            await fixture.ResetAsync();
        }
    }
}
