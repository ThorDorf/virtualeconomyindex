using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Ingestion.Shared;

/// <summary>
/// The connector folder of the section <c>Storage</c> (architecture sections 8 and 9.2), with its default in the fragment
/// <c>Configuration/Ingestion.ConnectorStorage.json</c>.
/// </summary>
public sealed class ConnectorStorageOptions
{
    public const string SectionName = "Storage";

    /// <summary>
    /// The folder under which each connector that prepares its snapshot in steps gets its own folder. A relative path is
    /// relative to the content root.
    /// </summary>
    [Required]
    public string ConnectorDataDirectory { get; set; } = "App_Data/connector-data";
}
