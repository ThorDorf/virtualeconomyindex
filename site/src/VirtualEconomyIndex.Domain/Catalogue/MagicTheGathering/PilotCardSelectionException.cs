namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>The selection rule found fewer cards than <see cref="PilotCardSelectionOptions.MinimumCards"/>; nothing is written.</summary>
public sealed class PilotCardSelectionException : Exception
{
    public PilotCardSelectionException(string message)
        : base(message)
    {
    }
}
