namespace VirtualEconomyIndex.Web.Pages.Tools.Shared;

/// <summary>
/// Describes one tool page. Each tool page task adds one implementation in its own folder and registers it in its own
/// module with <c>services.AddSingleton&lt;IToolDescriptor, …&gt;()</c>, so no central list of tools exists.
/// </summary>
public interface IToolDescriptor
{
    /// <summary>The literal slug of the tool in the route <c>/{gameSlug}/tools/{toolSlug}/</c>.</summary>
    string ToolSlug { get; }

    string GameSlug { get; }

    /// <summary>The key of the tool title in the resource file of <see cref="ResourceType"/>.</summary>
    string TitleResourceKey { get; }

    /// <summary>The key of the one-sentence summary in the resource file of <see cref="ResourceType"/>.</summary>
    string SummaryResourceKey { get; }

    /// <summary>The type whose resource file holds the tool's text.</summary>
    Type ResourceType { get; }

    /// <summary>The position in the tools hub and in related-tool lists; ascending.</summary>
    int Order { get; }

    IReadOnlyList<string> RelatedToolSlugs { get; }

    IReadOnlyList<string> RelatedGlossarySlugs { get; }

    /// <summary>The slug of the methodology page of the tool, or <see langword="null"/> when it has none.</summary>
    string? MethodologySlug { get; }

    /// <summary>The date of the last change of the tool's content, used by the tools sitemap section.</summary>
    DateOnly LastModifiedOn { get; }

    /// <summary>The colour of the tool on its page and in the tools hub: hue step 0 to 11, or null for the neutral ground.</summary>
    int? Tint => null;

    /// <summary>Our own drawing on the card of the tool (<see cref="Domain.Catalogue.ItemDrawing"/>), or null for none.</summary>
    string? ImageKey => null;
}
