using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Composition.Commands;
using VirtualEconomyIndex.Data.Seeding;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Data.Tests.Seeding;

[Trait("Category", "Integration")]
public sealed class SampleDataSeederTests : IClassFixture<SeededSampleDatabase>
{
    private readonly SeededSampleDatabase database;

    public SampleDataSeederTests(SeededSampleDatabase database)
    {
        this.database = database;
    }

    [Fact]
    public void The_first_run_wrote_the_data()
    {
        Assert.True(database.WasSeeded);
    }

    [Fact]
    public async Task Seeding_twice_returns_false_the_second_time_and_leaves_the_counts()
    {
        await using var context = database.CreateContext();
        var itemCountBefore = await context.Set<Item>().CountAsync();
        var variantCountBefore = await context.Set<ItemVariant>().CountAsync();

        await using var scope = database.Services.CreateAsyncScope();
        var seeded = await scope.ServiceProvider.GetRequiredService<SampleDataSeeder>()
            .SeedAsync(SampleDataTestHost.SampleTimeUtc.AddDays(3), CancellationToken.None);

        Assert.False(seeded);
        Assert.Equal(itemCountBefore, await context.Set<Item>().CountAsync());
        Assert.Equal(variantCountBefore, await context.Set<ItemVariant>().CountAsync());
    }

    [Fact]
    public async Task The_host_command_finds_the_seeded_database_and_succeeds()
    {
        await using var scope = database.Services.CreateAsyncScope();
        var commands = scope.ServiceProvider.GetServices<IHostCommand>().ToList();

        var command = Assert.Single(commands, candidate => candidate.Name == "seed-sample-data");
        Assert.Equal(0, await command.ExecuteAsync([], CancellationToken.None));
    }

    [Fact]
    public void Every_part_of_the_data_assembly_is_registered_in_order()
    {
        using var scope = database.Services.CreateScope();

        var orders = scope.ServiceProvider.GetServices<ISampleDataPart>().Select(part => part.Order).ToList();

        Assert.Contains(100, orders);
        Assert.Equal(orders.Order().ToList(), orders.OrderBy(order => order).ToList());
    }
}
