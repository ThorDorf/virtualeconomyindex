using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace VirtualEconomyIndex.Data.Context;

/// <summary>
/// Creates the context for <c>dotnet ef</c> (data model section 6). Creating a migration opens no connection, so the
/// local development connection string of architecture section 9.1 is used unless the environment variable
/// <c>ConnectionStrings__VirtualEconomyIndex</c> is set.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<VirtualEconomyIndexDbContext>
{
    public const string LocalDevelopmentConnectionString =
        "Server=localhost;Port=3307;Database=virtualeconomyindex;User ID=virtualeconomyindex;Password=development-only";

    public VirtualEconomyIndexDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder().AddEnvironmentVariables().Build();
        var connectionString = DatabaseConnectionString.IsPresent(configuration)
            ? DatabaseConnectionString.Read(configuration)
            : LocalDevelopmentConnectionString;

        var options = new DbContextOptionsBuilder<VirtualEconomyIndexDbContext>()
            .UseMySQL(connectionString)
            .Options;
        return new VirtualEconomyIndexDbContext(options);
    }
}
