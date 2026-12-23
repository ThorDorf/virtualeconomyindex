using Microsoft.AspNetCore.Razor.TagHelpers;

namespace VirtualEconomyIndex.Web.Components.TagHelpers;

/// <summary>
/// Writes <c>&lt;icon name="..." size="16" /&gt;</c> as an inline SVG that references one symbol of the sprite
/// (design document section 1.2: 16 or 20 pixels, decoration hidden from screen readers).
/// </summary>
[HtmlTargetElement("icon", TagStructure = TagStructure.WithoutEndTag)]
public sealed class IconTagHelper : TagHelper
{
    private const int DefaultSize = 16;
    private static readonly HashSet<int> AllowedSizes = new() { 16, 20, 24, 32 };

    /// <summary>The symbol name, one of <see cref="IconNames.All"/>.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Width and height in pixels: 16 (default), 20, 24 or 32.</summary>
    public int Size { get; set; } = DefaultSize;

    /// <inheritdoc />
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        if (!IconNames.All.Contains(Name))
        {
            throw new InvalidOperationException(
                $"The icon \"{Name}\" is not in the sprite wwwroot/images/icons.svg. Add it in a DES task first.");
        }

        if (!AllowedSizes.Contains(Size))
        {
            throw new InvalidOperationException(
                $"The icon size {Size} is not allowed for the icon \"{Name}\". Use 16, 20, 24 or 32.");
        }

        var sizeText = Size.ToString(System.Globalization.CultureInfo.InvariantCulture);

        var givenClass = output.Attributes.TryGetAttribute("class", out var attribute) ? " " + attribute.Value : null;

        output.TagName = "svg";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.Clear();
        output.Attributes.Add("class", $"icon icon--{sizeText}{givenClass}");
        output.Attributes.Add("width", sizeText);
        output.Attributes.Add("height", sizeText);
        output.Attributes.Add("aria-hidden", "true");
        output.Attributes.Add("focusable", "false");
        output.Content.SetHtmlContent($"<use href=\"/images/icons.svg#{Name}\"/>");
    }
}
