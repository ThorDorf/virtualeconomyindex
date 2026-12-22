using VirtualEconomyIndex.Web.Components.Navigation;

namespace VirtualEconomyIndex.Web.Tests.Components.Navigation;

/// <summary>Answers from a fixed set of available paths, or true for every path.</summary>
internal sealed class FakeNavigationTargetAvailability : INavigationTargetAvailability
{
    private readonly HashSet<string>? availablePaths;

    private FakeNavigationTargetAvailability(HashSet<string>? availablePaths)
    {
        this.availablePaths = availablePaths;
    }

    /// <summary>Every path is available.</summary>
    public static FakeNavigationTargetAvailability All { get; } = new(null);

    /// <summary>No path is available.</summary>
    public static FakeNavigationTargetAvailability None { get; } = new([]);

    /// <summary>Only the given paths are available.</summary>
    public static FakeNavigationTargetAvailability Only(params string[] paths) => new(new HashSet<string>(paths, StringComparer.Ordinal));

    public bool IsPausedAfterFailure { get; init; }

    public ValueTask<bool> IsContentAvailableAsync(string path, CancellationToken cancellationToken) =>
        ValueTask.FromResult(availablePaths is null || availablePaths.Contains(path));
}
