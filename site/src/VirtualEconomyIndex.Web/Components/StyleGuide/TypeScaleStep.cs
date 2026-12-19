namespace VirtualEconomyIndex.Web.Components.StyleGuide;

/// <summary>One step of the type scale: the token name without the prefix (<c>heading-2</c>) and its three values as written in <c>tokens.css</c>.</summary>
public sealed record TypeScaleStep(string Step, string Size, string LineHeight, string Weight);
