using System.Text.Encodings.Web;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Features.Embeds;

/// <summary>
/// The addresses of the frames and the snippet other sites paste. The link to us stands in the page of the other site, outside
/// the frame; its text is the name of this site and never a keyword (playbook 04 section 9).
/// </summary>
public sealed class EmbedLinks(IAbsoluteUrlBuilder absoluteUrlBuilder, IOptions<EmbedOptions> options, IOptions<SeoOptions> seoOptions)
{
    public const string ItemRoute = "/embed/v1/items/{gameSlug:game}/{itemSlug}/chart/";
    public const string IndexRoute = "/embed/v1/indexes/{indexSlug}/chart/";

    public bool IsEnabled => options.Value.Enabled;

    public string SiteName => seoOptions.Value.SiteName;

    public static string CasePath(string gameSlug, string containerSlug) => $"/{gameSlug}/cases/{containerSlug}/";

    /// <param name="gameSlug">The game.</param>
    /// <param name="itemSlug">The item or case.</param>
    /// <param name="variantSlug">The version to show; null follows the version the item page opens with.</param>
    public static string ItemFrame(string gameSlug, string itemSlug, string? variantSlug = null) =>
        $"/embed/v1/items/{gameSlug}/{itemSlug}/chart/?{DefaultQuery}{(variantSlug is null ? null : "&" + EmbedParameters.VariantParameter + "=" + variantSlug)}";

    public static string IndexFrame(string indexSlug) => $"/embed/v1/indexes/{indexSlug}/chart/?{DefaultQuery}";

    /// <summary>The HTML another site pastes.</summary>
    public string Snippet(string framePath, string pagePath, string frameTitle)
    {
        var encoder = HtmlEncoder.Default;
        return FormattableString.Invariant(
            $"""
            <div class="virtual-economy-index-embed">
              <iframe src="{encoder.Encode(absoluteUrlBuilder.Build(framePath))}" width="100%" height="{options.Value.FrameHeight}" loading="lazy" style="border:0" title="{encoder.Encode(frameTitle)}"></iframe>
              <p>Data: <a href="{encoder.Encode(absoluteUrlBuilder.Build(pagePath))}">{encoder.Encode(SiteName)}</a></p>
            </div>
            """);
    }

    private const string DefaultQuery = EmbedParameters.ThemeParameter + "=" + EmbedParameters.DarkTheme + "&" + EmbedParameters.RangeParameter + "=" + EmbedParameters.NinetyDays;
}
