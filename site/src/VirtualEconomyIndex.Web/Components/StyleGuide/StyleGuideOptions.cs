namespace VirtualEconomyIndex.Web.Components.StyleGuide;

/// <summary>The <c>StyleGuide</c> configuration section, with its default in <c>Configuration/Web.StyleGuide.json</c>.</summary>
public sealed class StyleGuideOptions
{
    public const string SectionName = "StyleGuide";

    /// <summary>When false, every <c>/style-guide/…</c> URL answers 404. Local development sets <c>StyleGuide__Enabled=true</c>.</summary>
    public bool Enabled { get; set; }
}
