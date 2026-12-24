using System.Text.Json;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Seo;

namespace VirtualEconomyIndex.Web.Pages.Play.SheepShearing;

/// <summary>
/// <c>/play/hitsuji/</c> in Japanese and <c>/play/sheep/</c> in English: shear a sheep, and what is left becomes a New Year card.
/// The page fills the window, without the header of the site, and sets no cookie.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Home)]
public sealed class SheepShearingModel(IStringLocalizer<SheepShearingModel> text) : PublicPageModel
{
    public const string JapaneseName = "hitsuji";
    public const string EnglishName = "sheep";
    public const string JapanesePath = "/play/" + JapaneseName + "/";
    public const string EnglishPath = "/play/" + EnglishName + "/";
    private const string PicturePath = "/images/sheep-shearing/link.jpg";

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
            wishes = this["Wishes"].Split('|'),
            greeting = this["Greeting"],
            date = this["Date"],
            isVertical = Language == "ja",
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
