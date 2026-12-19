namespace VirtualEconomyIndex.Ingestion.Shared;

/// <summary>Gives a connector that prepares its snapshot in steps its own folder (architecture section 5.1, decision DATA-9).</summary>
public interface IConnectorDataDirectory
{
    /// <summary>
    /// The full path of <c>&lt;Storage:ConnectorDataDirectory&gt;/&lt;connectorName&gt;/</c>, created when it does not exist.
    /// </summary>
    /// <exception cref="ArgumentException">The connector name is empty, or contains a path separator, <c>..</c> or a
    /// character that is not valid in a file name.</exception>
    string GetDirectory(string connectorName);
}
