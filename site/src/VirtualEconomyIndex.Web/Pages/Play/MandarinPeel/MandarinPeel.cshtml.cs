using System.Text.Json;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Seo;

namespace VirtualEconomyIndex.Web.Pages.Play.MandarinPeel;

/// <summary>
/// <c>/play/mikan/</c> in Japanese and <c>/play/mandarin/</c> in English: roll a mandarin over the table and its peel stays behind
/// as a drawing. The page fills the window, without the header of the site, and sets no cookie.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Home)]
public sealed class MandarinPeelModel(IStringLocalizer<MandarinPeelModel> text) : PublicPageModel
{
    public const string JapaneseName = "mikan";
    public const string EnglishName = "mandarin";
    public const string JapanesePath = "/play/" + JapaneseName + "/";
    public const string EnglishPath = "/play/" + EnglishName + "/";
    private const string PicturePath = "/images/mandarin-peel/link.jpg";

    /// <summary>The language tag of the page, which also starts the key of each of its texts.</summary>
    public string Language { get; private set; } = "ja";

    /// <summary>The texts the script writes, as JSON.</summary>
    public string ScriptTexts { get; private set; } = string.Empty;

    public string this[string key] => text[$"{Language}.{key}"].Value;

    public void OnGet(string name)
    {
        Language = name == EnglishName ? "en" : "ja";
        ScriptTexts = JsonSerializer.Serialize(new
        {
            titles = this["Titles"].Split('|'),
            untitled = this["Untitled"],
            material = this["Material"],
            made = this["Made"],
            share = this["Share"],
        });
        Metadata.Title = this["PageTitle"];
        Metadata.Description = this["PageDescription"];
        Metadata.CanonicalPath = name == EnglishName ? EnglishPath : JapanesePath;
        Metadata.IndexState = IndexState.Indexable;
        Metadata.OpenGraph.ImagePath = PicturePath;
        Metadata.OpenGraph.ImageAlternativeText = this["PictureText"];
    }
}
