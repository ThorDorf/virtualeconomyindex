using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Composition.Commands;
using VirtualEconomyIndex.Data.Seeding;

namespace VirtualEconomyIndex.Data.Tests.Seeding;

public sealed class SeedSampleDataHostCommandTests
{
    // The connection string is never used: the command refuses before it touches the database.
    private const string UnusedConnectionString = "Server=127.0.0.1;Port=1;Database=unused;User ID=unused;Password=unused";

    [Fact]
    public async Task The_command_refuses_in_Production()
    {
        await using var services = SampleDataTestHost.Create(UnusedConnectionString, "Production");
        await using var scope = services.CreateAsyncScope();
        var command = scope.ServiceProvider.GetServices<IHostCommand>().Single(candidate => candidate.Name == "seed-sample-data");

        var exitCode = await command.ExecuteAsync([], CancellationToken.None);

        Assert.Equal(1, exitCode);
    }

    [Fact]
    public void The_command_is_named_seed_sample_data()
    {
        Assert.Equal("seed-sample-data", SeedSampleDataHostCommand.CommandName);
    }
}
