namespace VirtualEconomyIndex.Web.Pages.Tools.Shared;

/// <summary>Every registered <see cref="IToolDescriptor"/>, looked up by game and tool slug.</summary>
public sealed class ToolCatalogue(IEnumerable<IToolDescriptor> descriptors)
{
    private readonly IReadOnlyList<IToolDescriptor> allDescriptors = descriptors
        .OrderBy(descriptor => descriptor.Order)
        .ThenBy(descriptor => descriptor.ToolSlug, StringComparer.Ordinal)
        .ToList();

    /// <summary>The tools of one game, sorted by <see cref="IToolDescriptor.Order"/>, then by tool slug.</summary>
    public IReadOnlyList<IToolDescriptor> GetTools(string gameSlug)
    {
        ArgumentNullException.ThrowIfNull(gameSlug);

        return allDescriptors
            .Where(descriptor => string.Equals(descriptor.GameSlug, gameSlug, StringComparison.Ordinal))
            .ToList();
    }

    /// <summary>The tools of every game with this tool slug, in the order of <see cref="GetTools"/>.</summary>
    public IEnumerable<IToolDescriptor> FindInEveryGame(string toolSlug) =>
        allDescriptors.Where(descriptor => string.Equals(descriptor.ToolSlug, toolSlug, StringComparison.Ordinal));

    /// <summary>The tool with the given slugs, or <see langword="null"/> when there is none.</summary>
    public IToolDescriptor? Find(string gameSlug, string toolSlug)
    {
        ArgumentNullException.ThrowIfNull(gameSlug);
        ArgumentNullException.ThrowIfNull(toolSlug);

        return allDescriptors.FirstOrDefault(descriptor =>
            string.Equals(descriptor.GameSlug, gameSlug, StringComparison.Ordinal)
            && string.Equals(descriptor.ToolSlug, toolSlug, StringComparison.Ordinal));
    }
}
