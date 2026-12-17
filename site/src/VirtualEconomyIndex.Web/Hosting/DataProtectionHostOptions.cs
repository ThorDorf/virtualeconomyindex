using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Hosting;

/// <summary>The <c>DataProtection</c> configuration section (architecture sections 8 and 9.2).</summary>
public sealed class DataProtectionHostOptions
{
    public const string SectionName = "DataProtection";

    /// <summary>
    /// Folder of the data protection keys, kept across publishes and recycles. A relative path resolves against the
    /// content root.
    /// </summary>
    [Required(AllowEmptyStrings = false)]
    public string KeysDirectory { get; set; } = string.Empty;
}
