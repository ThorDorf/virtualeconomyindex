using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Ingestion.Shared;

/// <summary>
/// <see cref="IConnectorDataDirectory"/> under <see cref="ConnectorStorageOptions.ConnectorDataDirectory"/>. A relative
/// setting is combined with <see cref="IHostEnvironment.ContentRootPath"/>, as the catalogue client does with its folder.
/// </summary>
public sealed class ConnectorDataDirectory(IOptionsMonitor<ConnectorStorageOptions> storageOptions, IHostEnvironment hostEnvironment) : IConnectorDataDirectory
{
    // Both separators on every platform, so a name that is a path on Windows (the production host) is refused everywhere.
    private static readonly char[] PathSeparators = ['/', '\\'];

    public string GetDirectory(string connectorName)
    {
        ValidateConnectorName(connectorName);

        var root = storageOptions.CurrentValue.ConnectorDataDirectory;
        var rootPath = Path.IsPathRooted(root) ? root : Path.Combine(hostEnvironment.ContentRootPath, root);
        var directory = Path.GetFullPath(Path.Combine(rootPath, connectorName));
        Directory.CreateDirectory(directory);
        return directory;
    }

    private static void ValidateConnectorName(string connectorName)
    {
        if (string.IsNullOrWhiteSpace(connectorName))
        {
            throw new ArgumentException("The connector name is empty.", nameof(connectorName));
        }

        if (connectorName.Contains("..", StringComparison.Ordinal))
        {
            throw new ArgumentException($"The connector name '{connectorName}' contains '..'.", nameof(connectorName));
        }

        if (connectorName.IndexOfAny(PathSeparators) >= 0)
        {
            throw new ArgumentException($"The connector name '{connectorName}' contains a path separator.", nameof(connectorName));
        }

        if (connectorName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            throw new ArgumentException($"The connector name '{connectorName}' contains a character that is not valid in a file name.", nameof(connectorName));
        }
    }
}
