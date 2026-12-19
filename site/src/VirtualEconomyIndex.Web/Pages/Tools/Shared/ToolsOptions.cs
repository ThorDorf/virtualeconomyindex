namespace VirtualEconomyIndex.Web.Pages.Tools.Shared;

/// <summary>The <c>Tools</c> configuration section, with its defaults in <c>Configuration/Web.Tools.json</c>.</summary>
public sealed class ToolsOptions
{
    public const string SectionName = "Tools";

    /// <summary>When true, related-glossary links are shown (the glossary pages must exist first).</summary>
    public bool GlossaryLinksEnabled { get; set; }

    /// <summary>When true, methodology links are shown (the methodology pages must exist first).</summary>
    public bool MethodologyLinksEnabled { get; set; }
}
