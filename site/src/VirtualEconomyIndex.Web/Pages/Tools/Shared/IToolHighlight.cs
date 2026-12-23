namespace VirtualEconomyIndex.Web.Pages.Tools.Shared;

/// <summary>The answer of one tool as it stands on its card in the overview. A tool registers its own in its module.</summary>
public interface IToolHighlight
{
    /// <summary>The slug of the tool, the same as <see cref="IToolDescriptor.ToolSlug"/>.</summary>
    string ToolSlug { get; }

    /// <summary>The answer the tool opens with, or null when it has none at the current prices.</summary>
    Task<ToolHighlight?> GetAsync(string gameSlug, CancellationToken cancellationToken);
}
