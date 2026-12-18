using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.Mvc.Razor.Compilation;

namespace VirtualEconomyIndex.Web.Components.StyleGuide;

/// <summary>
/// Reads the compiled views through <see cref="ViewsFeature"/> (never the disk, so a published site finds them too) and
/// keeps those at <c>/Pages/StyleGuide/Examples/_{Name}.cshtml</c>.
/// </summary>
public sealed class StyleGuideExampleCatalogue : IStyleGuideExampleCatalogue
{
    private readonly Lazy<IReadOnlyList<StyleGuideExample>> examples;

    public StyleGuideExampleCatalogue(ApplicationPartManager applicationPartManager)
    {
        ArgumentNullException.ThrowIfNull(applicationPartManager);
        examples = new Lazy<IReadOnlyList<StyleGuideExample>>(() => FindExamples(applicationPartManager));
    }

    public IReadOnlyList<StyleGuideExample> Examples => examples.Value;

    public StyleGuideExample? Find(string kebabName)
    {
        ArgumentNullException.ThrowIfNull(kebabName);
        return Examples.FirstOrDefault(example => string.Equals(example.KebabName, kebabName, StringComparison.Ordinal));
    }

    private static List<StyleGuideExample> FindExamples(ApplicationPartManager applicationPartManager)
    {
        var feature = new ViewsFeature();
        applicationPartManager.PopulateFeature(feature);
        return feature.ViewDescriptors
            .Select(descriptor => StyleGuideExample.FromViewPath(descriptor.RelativePath))
            .OfType<StyleGuideExample>()
            .DistinctBy(example => example.ViewPath, StringComparer.Ordinal)
            .OrderBy(example => example.Name, StringComparer.Ordinal)
            .ToList();
    }
}
