using Microsoft.Extensions.Configuration;

namespace VirtualEconomyIndex.Data.Context;

/// <summary>
/// The one connection string of the site, <c>ConnectionStrings:VirtualEconomyIndex</c> (architecture section 8).
/// Both drivers read it: <c>MySql.Data</c> through Entity Framework Core and <c>MySqlConnector</c> through the
/// singleton <c>MySqlDataSource</c>, so it may use only keys both accept (<c>Server</c>, <c>Port</c>, <c>Database</c>,
/// <c>User ID</c>, <c>Password</c>).
/// </summary>
public static class DatabaseConnectionString
{
    public const string Name = "VirtualEconomyIndex";

    public const string ConfigurationKey = "ConnectionStrings:" + Name;

    public const string MissingMessage =
        "The connection string " + ConfigurationKey + " is missing or empty. Set it in appsettings.Development.json "
        + "for local development, or in the environment variable ConnectionStrings__" + Name + ".";

    /// <summary>Returns the connection string, or throws <see cref="InvalidOperationException"/> with <see cref="MissingMessage"/>.</summary>
    public static string Read(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var connectionString = configuration.GetConnectionString(Name);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(MissingMessage);
        }

        return connectionString;
    }

    /// <summary>True when the connection string is present and not blank.</summary>
    public static bool IsPresent(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        return !string.IsNullOrWhiteSpace(configuration.GetConnectionString(Name));
    }
}
