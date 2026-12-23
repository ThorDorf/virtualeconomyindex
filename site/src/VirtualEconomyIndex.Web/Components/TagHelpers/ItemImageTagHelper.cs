using System.Globalization;
using System.Net;
using Microsoft.AspNetCore.Razor.TagHelpers;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Components.ItemImage;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Features.Images;

namespace VirtualEconomyIndex.Web.Components.TagHelpers;

/// <summary>
/// Writes <c>&lt;item-image image-key="..." alt="..." size="256" /&gt;</c> (design document section 4.4). Every address comes
/// from <see cref="IItemImageUrlProvider"/>; the markup depends on its mode: one <c>img</c> for Steam hot-linking, a
/// <c>picture</c> for self-hosted files, and a placeholder box for the placeholder mode or an empty key.
/// </summary>
[HtmlTargetElement("item-image")]
public sealed class ItemImageTagHelper : TagHelper
{
    private const string MissingIconSizeText = "24";
    private const string FramedStyleName = "framed-image";
    private readonly IItemImageUrlProvider urlProvider;
    private readonly IItemPictureColour? pictureColour;
    private readonly IPageStyleRegistry? pageStyleRegistry;

    public ItemImageTagHelper(IItemImageUrlProvider urlProvider, IItemPictureColour? pictureColour = null, IPageStyleRegistry? pageStyleRegistry = null)
    {
        ArgumentNullException.ThrowIfNull(urlProvider);
        this.urlProvider = urlProvider;
        this.pictureColour = pictureColour;
        this.pageStyleRegistry = pageStyleRegistry;
    }

    /// <summary>The catalogue's <c>icon_url</c> value; empty or null shows the placeholder box.</summary>
    [HtmlAttributeName("image-key")]
    public string? ImageKey { get; set; }

    /// <summary>The alternative text; empty when the item name is printed beside the image.</summary>
    [HtmlAttributeName("alt")]
    public string Alt { get; set; } = string.Empty;

    /// <summary>The width in pixels: 64, 128, 256 or 512.</summary>
    [HtmlAttributeName("size")]
    public int Size { get; set; }

    /// <summary>True for the one image per page that is loaded eagerly with high priority.</summary>
    [HtmlAttributeName("priority")]
    public bool Priority { get; set; }

    /// <inheritdoc />
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(output);

        if (!ItemImageSize.Allowed.Contains(Size))
        {
            throw new InvalidOperationException(
                $"The item image size {Size} is not allowed. Use {string.Join(", ", ItemImageSize.Allowed)}.");
        }

        var sizeText = Size.ToString(CultureInfo.InvariantCulture);
        var heightText = ItemImageSize.HeightFor(Size).ToString(CultureInfo.InvariantCulture);
        var classes = "item-image item-image--" + sizeText;
        if (pictureColour?.IsFramed(ImageKey) == true)
        {
            classes += " item-image--framed";
            pageStyleRegistry?.Require(FramedStyleName);
        }

        var existingClass = output.Attributes.TryGetAttribute("class", out var classAttribute) ? classAttribute.Value?.ToString() : null;
        if (!string.IsNullOrWhiteSpace(existingClass))
        {
            classes += " " + existingClass;
        }

        output.Attributes.RemoveAll("image-key");
        output.Attributes.RemoveAll("alt");
        output.Attributes.RemoveAll("size");
        output.Attributes.RemoveAll("priority");

        var singleUrl = urlProvider.GetUrl(ImageKey, Size);
        if (singleUrl is null)
        {
            WriteMissing(output, classes);
            return;
        }

        var cardSourceSet = urlProvider.GetCardSourceSet(ImageKey);
        if (cardSourceSet is not null)
        {
            classes += " item-image--card";
        }

        if (urlProvider.IsPixelPicture(ImageKey))
        {
            classes += " item-image--pixels";
        }
        else if (urlProvider.IsSmallPicture(ImageKey))
        {
            classes += " item-image--small";
        }

        var doubleUrl = urlProvider.GetUrl(ImageKey, Size * 2);
        var loading = Priority
            ? "loading=\"eager\" fetchpriority=\"high\" decoding=\"async\""
            : "loading=\"lazy\" decoding=\"async\"";

        // One file for every size is a drawing too.
        if (urlProvider.Mode == ItemImageMode.SelfHosted && !ItemDrawing.IsDrawing(ImageKey) && singleUrl != doubleUrl)
        {
            WriteSelfHosted(output, classes, sizeText, heightText, loading);
            return;
        }

        output.TagName = "img";
        output.TagMode = TagMode.StartTagOnly;
        output.Attributes.SetAttribute("class", classes);
        output.Attributes.SetAttribute("src", singleUrl);
        if (cardSourceSet is not null)
        {
            // A card stands upright in the 4 to 3 box, so the browser chooses by the width of the box.
            output.Attributes.SetAttribute("srcset", cardSourceSet);
            output.Attributes.SetAttribute("sizes", (Priority ? string.Empty : "auto, ") + sizeText + "px");
        }
        else if (doubleUrl is not null && doubleUrl != singleUrl)
        {
            output.Attributes.SetAttribute("srcset", doubleUrl + " 2x");
        }

        output.Attributes.SetAttribute("width", sizeText);
        output.Attributes.SetAttribute("height", heightText);
        output.Attributes.SetAttribute("alt", Alt);
        AddLoadingAttributes(output);
    }

    private void WriteSelfHosted(TagHelperOutput output, string classes, string sizeText, string heightText, string loading)
    {
        var avifSingle = urlProvider.GetUrl(ImageKey, Size, ItemImageFormat.Avif);
        var avifDouble = urlProvider.GetUrl(ImageKey, Size * 2, ItemImageFormat.Avif);
        var webpSingle = urlProvider.GetUrl(ImageKey, Size, ItemImageFormat.WebP);
        var webpDouble = urlProvider.GetUrl(ImageKey, Size * 2, ItemImageFormat.WebP);

        output.TagName = "picture";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", classes);

        var html = new System.Text.StringBuilder();
        if (avifSingle is not null)
        {
            html.Append("<source type=\"image/avif\" srcset=\"").Append(Encode(avifSingle)).Append(" 1x");
            if (avifDouble is not null)
            {
                html.Append(", ").Append(Encode(avifDouble)).Append(" 2x");
            }

            html.Append("\">");
        }

        html.Append("<img src=\"").Append(Encode(webpSingle ?? avifSingle ?? string.Empty)).Append('"');
        if (webpDouble is not null)
        {
            html.Append(" srcset=\"").Append(Encode(webpDouble)).Append(" 2x\"");
        }

        html.Append(" width=\"").Append(sizeText).Append("\" height=\"").Append(heightText).Append('"');
        html.Append(" alt=\"").Append(Encode(Alt)).Append("\" ").Append(loading).Append('>');
        output.Content.SetHtmlContent(html.ToString());
    }

    private void WriteMissing(TagHelperOutput output, string classes)
    {
        output.TagName = "span";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", classes + " item-image--missing");
        if (!string.IsNullOrEmpty(Alt))
        {
            output.Attributes.SetAttribute("role", "img");
            output.Attributes.SetAttribute("aria-label", Alt);
        }

        output.Content.SetHtmlContent(
            $"<svg class=\"icon icon--{MissingIconSizeText} item-image__icon\" width=\"{MissingIconSizeText}\" height=\"{MissingIconSizeText}\" aria-hidden=\"true\" focusable=\"false\"><use href=\"/images/icons.svg#{IconNames.ImageOff}\"/></svg>");
    }

    private void AddLoadingAttributes(TagHelperOutput output)
    {
        if (Priority)
        {
            output.Attributes.SetAttribute("loading", "eager");
            output.Attributes.SetAttribute("fetchpriority", "high");
        }
        else
        {
            output.Attributes.SetAttribute("loading", "lazy");
        }

        output.Attributes.SetAttribute("decoding", "async");
    }

    private static string Encode(string value) => WebUtility.HtmlEncode(value);
}
