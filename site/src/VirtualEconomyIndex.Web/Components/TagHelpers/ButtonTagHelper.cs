using Microsoft.AspNetCore.Razor.TagHelpers;
using VirtualEconomyIndex.Web.Components.Button;

namespace VirtualEconomyIndex.Web.Components.TagHelpers;

/// <summary>
/// Styles a <c>button</c> or <c>a</c> that acts as a button (design document section 4.7).
/// Writes the classes <c>button button--{variant} button--{size}</c>, removes the <c>button-*</c> attributes, and
/// prepends the icon (16 pixels). A loading button is <c>aria-busy</c> and disabled, and shows the loader icon.
/// </summary>
[HtmlTargetElement("button", Attributes = VariantAttributeName)]
[HtmlTargetElement("a", Attributes = VariantAttributeName)]
public sealed class ButtonTagHelper : TagHelper
{
    private const string VariantAttributeName = "button-variant";
    private const string SizeAttributeName = "button-size";
    private const string IconAttributeName = "button-icon";
    private const string LoadingAttributeName = "button-loading";
    private const string IconSizeText = "16";

    /// <summary>The variant; the attribute <c>button-variant</c> selects the element.</summary>
    [HtmlAttributeName(VariantAttributeName)]
    public ButtonVariant Variant { get; set; } = ButtonVariant.Secondary;

    /// <summary>The size; defaults to medium.</summary>
    [HtmlAttributeName(SizeAttributeName)]
    public ButtonSize Size { get; set; } = ButtonSize.Medium;

    /// <summary>The icon name, one of <see cref="IconNames.All"/>, or null.</summary>
    [HtmlAttributeName(IconAttributeName)]
    public string? Icon { get; set; }

    /// <summary>When true the button is busy: <c>aria-busy</c>, disabled, and the loader icon replaces the icon.</summary>
    [HtmlAttributeName(LoadingAttributeName)]
    public bool Loading { get; set; }

    /// <inheritdoc />
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(output);

        if (Icon is not null && !IconNames.All.Contains(Icon))
        {
            throw new InvalidOperationException(
                $"The icon \"{Icon}\" is not in the sprite wwwroot/images/icons.svg. Add it in a DES task first.");
        }

        var childContent = await output.GetChildContentAsync();
        var hasContent = !childContent.IsEmptyOrWhiteSpace;
        var iconOnly = !hasContent && (Icon is not null || Loading);
        if (iconOnly && !output.Attributes.ContainsName("aria-label"))
        {
            throw new InvalidOperationException(
                "An icon-only button needs an aria-label: the button has no visible text.");
        }

        var classes = new List<string>
        {
            "button",
            "button--" + Variant.ToString().ToLowerInvariant(),
            "button--" + Size.ToString().ToLowerInvariant(),
        };
        if (iconOnly)
        {
            classes.Add("button--icon-only");
        }

        if (output.Attributes.TryGetAttribute("class", out var existingClass) && existingClass.Value is not null)
        {
            classes.Add(existingClass.Value.ToString()!);
        }

        output.Attributes.RemoveAll(VariantAttributeName);
        output.Attributes.RemoveAll(SizeAttributeName);
        output.Attributes.RemoveAll(IconAttributeName);
        output.Attributes.RemoveAll(LoadingAttributeName);
        output.Attributes.SetAttribute("class", string.Join(' ', classes));

        if (Loading)
        {
            output.Attributes.SetAttribute("aria-busy", "true");
            output.Attributes.SetAttribute("disabled", "disabled");
        }

        var iconName = Loading ? IconNames.Loader : Icon;
        if (iconName is not null)
        {
            output.PreContent.SetHtmlContent(IconHtml(iconName, Loading));
        }
    }

    // The same markup as the icon tag helper writes (Components/TagHelpers/IconTagHelper.cs), with the button's icon class.
    private static string IconHtml(string iconName, bool spinning)
    {
        var spinnerClass = spinning ? " button__icon--spinner" : string.Empty;
        return $"<svg class=\"icon icon--{IconSizeText} button__icon{spinnerClass}\" width=\"{IconSizeText}\" height=\"{IconSizeText}\" aria-hidden=\"true\" focusable=\"false\"><use href=\"/images/icons.svg#{iconName}\"/></svg>";
    }
}
