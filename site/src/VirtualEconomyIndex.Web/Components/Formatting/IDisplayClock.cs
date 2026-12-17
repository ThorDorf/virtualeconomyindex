namespace VirtualEconomyIndex.Web.Components.Formatting;

/// <summary>The current time as components must read it, so the style guide can fix it (design document section 10).</summary>
public interface IDisplayClock
{
    /// <summary>The current time in Coordinated Universal Time.</summary>
    DateTimeOffset UtcNow { get; }
}
