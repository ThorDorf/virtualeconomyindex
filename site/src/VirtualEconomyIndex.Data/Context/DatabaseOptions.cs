using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Data.Context;

/// <summary>
/// The <c>Database</c> configuration section (architecture section 8), with its defaults in
/// <c>Configuration/Data.Database.json</c>.
/// </summary>
public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    /// <summary>
    /// Command timeout of the Entity Framework Core context, in seconds. MySQL ends a reading query of the context itself after the
    /// same time (<see cref="QueryTimeLimitInterceptor"/>).
    /// </summary>
    [Range(1, 3600)]
    public int CommandTimeoutSeconds { get; set; } = 30;

    /// <summary>
    /// A connection that a page or job step did not use for longer than this is opened again before its next query. It must be
    /// shorter than <c>wait_timeout</c> of the server.
    /// </summary>
    [Range(1, 3600)]
    public int MaximumIdleSeconds { get; set; } = 10;

    /// <summary>
    /// When true, <c>MigrateDatabaseAtStartAsync</c> applies pending migrations before the application serves requests.
    /// False in the fragment; the Web host's <c>appsettings.json</c> switches it on (FND-012).
    /// </summary>
    public bool MigrateAtStart { get; set; }
}
