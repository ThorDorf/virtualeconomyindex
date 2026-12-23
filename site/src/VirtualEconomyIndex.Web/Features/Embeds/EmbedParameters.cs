using VirtualEconomyIndex.Web.Components.ChartRendering;

namespace VirtualEconomyIndex.Web.Features.Embeds;

/// <summary>
/// The query parameters of a frame. An unknown value falls back to the default, so that a frame on another site never breaks,
/// and no value shows more than the 90 free days (decision MON-1).
/// </summary>
public sealed record EmbedParameters(string Theme, ChartRange Range, string? VariantSlug)
{
    public const string ThemeParameter = "theme";
    public const string RangeParameter = "range";
    public const string VariantParameter = "variant";
    public const string DarkTheme = "dark";
    public const string LightTheme = "light";
    public const string ThirtyDays = "30-days";
    public const string NinetyDays = "90-days";

    public static EmbedParameters Parse(IQueryCollection query)
    {
        ArgumentNullException.ThrowIfNull(query);

        string? variantSlug = query[VariantParameter];
        return new EmbedParameters(
            query[ThemeParameter] == LightTheme ? LightTheme : DarkTheme,
            query[RangeParameter] == ThirtyDays ? ChartRange.ThirtyDays : ChartRange.NinetyDays,
            string.IsNullOrWhiteSpace(variantSlug) ? null : variantSlug);
    }
}
