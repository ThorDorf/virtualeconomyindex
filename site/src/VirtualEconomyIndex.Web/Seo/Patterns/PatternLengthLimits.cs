namespace VirtualEconomyIndex.Web.Seo.Patterns;

/// <summary>The length rules of playbook section 3.1, applied only inside this folder.</summary>
internal static class PatternLengthLimits
{
    public const int TitleMaximum = 60;
    public const int DescriptionMinimum = 120;
    public const int DescriptionMaximum = 155;
    public const int DescriptionCutLength = DescriptionMaximum - 1;
}
