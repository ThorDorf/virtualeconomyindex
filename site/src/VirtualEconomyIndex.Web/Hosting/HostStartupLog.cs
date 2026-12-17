using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Hosting;

/// <summary>Log messages of <c>Program.cs</c>.</summary>
public static partial class HostStartupLog
{
    /// <summary>Logs <see cref="ModuleCatalogue.Describe"/> at <see cref="LogLevel.Information"/>.</summary>
    public static void LogModuleCatalogue(ILogger logger, ModuleCatalogue catalogue)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(catalogue);

        if (logger.IsEnabled(LogLevel.Information))
        {
            var description = catalogue.Describe();
            ModuleCatalogueLoaded(logger, description);
        }
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "Module catalogue: {CatalogueDescription}")]
    private static partial void ModuleCatalogueLoaded(ILogger logger, string catalogueDescription);
}
