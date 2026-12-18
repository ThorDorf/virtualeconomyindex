namespace VirtualEconomyIndex.Web.Components.StyleGuide;

/// <summary>Every style guide example found by file path (decision REPO-3).</summary>
public interface IStyleGuideExampleCatalogue
{
    /// <summary>The examples, sorted by name in ordinal order.</summary>
    IReadOnlyList<StyleGuideExample> Examples { get; }

    /// <summary>The example whose kebab-case name is given, or <c>null</c>.</summary>
    StyleGuideExample? Find(string kebabName);
}
