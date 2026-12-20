namespace VirtualEconomyIndex.Web.Components.EmptyState;

/// <summary>The data the empty state view prints. <see cref="ActionText"/> and <see cref="ActionUrl"/> are both null or both set.</summary>
public sealed record EmptyStateViewModel(
    string Title,
    string Text,
    string Icon,
    string? ActionText,
    string? ActionUrl);
