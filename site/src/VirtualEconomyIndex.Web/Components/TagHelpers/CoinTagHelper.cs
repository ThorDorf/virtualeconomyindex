using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Razor.TagHelpers;
using VirtualEconomyIndex.Web.Components.Formatting;

namespace VirtualEconomyIndex.Web.Components.TagHelpers;

/// <summary>
/// Draws the coins beside every price of a page in copper: the letters of "13g 64s 47c" become a gold, a silver and a copper
/// coin (<c>Styles/components/coin.css</c>). It works on the elements whose class ends with <c>numeric</c>, which hold the
/// figures of the site, and on <c>coin-text</c>, which leaves no element of its own, for the others. The letters stay in the text for screen readers, search engines and copying. Other pages are untouched.
/// </summary>
[HtmlTargetElement("span", Attributes = NumericClass)]
[HtmlTargetElement("dd", Attributes = NumericClass)]
[HtmlTargetElement("p", Attributes = NumericClass)]
[HtmlTargetElement(TextElement)]
public sealed partial class CoinTagHelper(IDisplayFormatter formatter) : TagHelper
{
    private const string TextElement = "coin-text";
    private const string NumericClass = "[class$='numeric']";

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(output);
        if (output.TagName == TextElement)
        {
            output.TagName = null;
        }

        if (formatter.GameCurrencyCode != DisplayFormatter.CopperCode)
        {
            return;
        }

        var content = (await output.GetChildContentAsync()).GetContent();
        output.Content.SetHtmlContent(Draw(content));
    }

    /// <summary>The markup with a coin in place of every letter that directly follows a number.</summary>
    internal static string Draw(string html) => Coin().Replace(
        html,
        match => match.Groups["count"].Value + $"<span class=\"coin coin--{Metal(match.Groups["coin"].Value)}\">{match.Groups["coin"].Value}</span>");

    private static string Metal(string letter) => letter switch
    {
        "g" => "gold",
        "s" => "silver",
        _ => "copper",
    };

    /// <summary>A number directly followed by one of the three letters, outside of a tag.</summary>
    [GeneratedRegex(@"(?<![\w.,#&-])(?<count>[0-9][0-9,]*)(?<coin>[gsc])\b(?![^<>]*>)", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Coin();
}
