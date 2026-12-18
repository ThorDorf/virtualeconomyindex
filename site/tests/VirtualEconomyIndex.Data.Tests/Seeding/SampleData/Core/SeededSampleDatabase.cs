using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Seeding;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Seeding;

/// <summary>A fresh MySQL container, migrated and seeded at <see cref="SampleDataTestHost.SampleTimeUtc"/>, owned by one test class.</summary>
public sealed class SeededSampleDatabase : IAsyncLifetime
{
    private readonly MySqlContainerFixture container = new();
    private ServiceProvider? services;

    public MySqlContainerFixture Container => container;

    public bool WasSeeded { get; private set; }

    public ServiceProvider Services => services ?? throw new InvalidOperationException("The database is not initialised.");

    public async Task InitializeAsync()
    {
        await container.InitializeAsync();
        services = SampleDataTestHost.Create(container.ConnectionString);
        await using var scope = services.CreateAsyncScope();
        WasSeeded = await scope.ServiceProvider.GetRequiredService<SampleDataSeeder>()
            .SeedAsync(SampleDataTestHost.SampleTimeUtc, CancellationToken.None);
    }

    public async Task DisposeAsync()
    {
        if (services is not null)
        {
            await services.DisposeAsync();
        }

        await container.DisposeAsync();
    }

    public VirtualEconomyIndexDbContext CreateContext() => container.CreateContext();
}
