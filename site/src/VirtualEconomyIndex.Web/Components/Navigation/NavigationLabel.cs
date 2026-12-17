using Microsoft.Extensions.Localization;

namespace VirtualEconomyIndex.Web.Components.Navigation;

/// <summary>Turns the resource reference of a <see cref="NavigationEntry"/> into its localised label.</summary>
public static class NavigationLabel
{
    public static string Resolve(NavigationEntry entry, IStringLocalizerFactory factory)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(factory);

        return factory.Create(entry.ResourceType)[entry.LabelResourceKey].Value;
    }
}
