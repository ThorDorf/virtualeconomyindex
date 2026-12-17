namespace VirtualEconomyIndex.Web.Components.Formatting;

/// <summary>How a change is shown (design document section 5.6); decided after rounding to one decimal.</summary>
public enum ChangeDirection
{
    /// <summary>Rounds to above 0.0.</summary>
    Gain,

    /// <summary>Rounds to below 0.0.</summary>
    Loss,

    /// <summary>Rounds to 0.0.</summary>
    Neutral,

    /// <summary>No value.</summary>
    Missing,
}
