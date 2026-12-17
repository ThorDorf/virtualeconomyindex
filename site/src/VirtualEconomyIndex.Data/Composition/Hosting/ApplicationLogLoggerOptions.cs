using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Logging;

namespace VirtualEconomyIndex.Data.Composition.Hosting;

/// <summary>The <c>Logging:Database</c> configuration section (architecture section 8) of <see cref="ApplicationLogLoggerProvider"/>.</summary>
public sealed class ApplicationLogLoggerOptions
{
    public const string SectionName = "Logging:Database";

    /// <summary>Entries at or above this level are written to <c>application_log</c>.</summary>
    [EnumDataType(typeof(LogLevel))]
    public LogLevel MinimumLevel { get; set; } = LogLevel.Warning;

    /// <summary>Entries held in memory before the oldest is dropped.</summary>
    [Range(1, 1_000_000)]
    public int QueueCapacity { get; set; } = 1000;
}
