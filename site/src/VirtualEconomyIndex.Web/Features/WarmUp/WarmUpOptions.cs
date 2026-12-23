using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Features.WarmUp;

/// <summary>The <c>WarmUp</c> configuration section, with its defaults in <c>Configuration/Web.WarmUp.json</c>.</summary>
public sealed class WarmUpOptions
{
    public const string SectionName = "WarmUp";

    public bool Enabled { get; set; }

    /// <summary>Also prepares the hub page of every released game.</summary>
    public bool IncludesGameHubs { get; set; }

    /// <summary>All pages of one round together may take this long; the rest waits for the next round.</summary>
    [Range(1, 45)]
    public int TimeoutSeconds { get; set; } = 20;

    /// <summary>The pages to prepare: the most visited ones and one of every kind. A page that does not exist costs nothing.</summary>
    public IList<string> Paths { get; } = [];
}
