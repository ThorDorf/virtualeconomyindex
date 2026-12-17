using Microsoft.Extensions.Logging;
using MySqlConnector;
using VirtualEconomyIndex.Data.Writers;

namespace VirtualEconomyIndex.Data.Tests.Writers.RetentionDeleter;

/// <summary>Reaches the internal implementation, which is registered only through <c>AddRetentionDeleter</c>.</summary>
internal static class RetentionDeleterAccess
{
    public static IRetentionDeleter Create(MySqlDataSource dataSource, TimeProvider timeProvider, ILoggerFactory loggerFactory)
    {
        return new Data.Writers.RetentionDeleter(dataSource, timeProvider, loggerFactory.CreateLogger<Data.Writers.RetentionDeleter>());
    }

    public static string Statement(RetentionTable table)
    {
        return Data.Writers.RetentionDeleter.BuildStatement(table);
    }
}
