using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Localization;
using System.Text.Encodings.Web;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Components.RelativeTime;

namespace VirtualEconomyIndex.Web.Components.TagHelpers;

/// <summary>
/// <c>&lt;time relative-to="…" relative-prefix="…"&gt;&lt;/time&gt;</c> (design document section 4.1). Writes a <c>time</c>
/// element whose text is the age of the value at render time, so the text is right on cached pages. The script
/// <c>relative-time.js</c> recomputes the text every 60 seconds from the phrases written as <c>data-</c> attributes.
/// The attribute <c>relative-to</c> selects the element, so it is required.
/// </summary>
[HtmlTargetElement("time", Attributes = "relative-to")]
public sealed class RelativeTimeTagHelper : TagHelper
{
    public const string ScriptName = "relative-time";
    private const string ClassName = "relative-time";
    private const string PrefixClassName = "relative-time__prefix";

    private readonly IDisplayFormatter displayFormatter;
    private readonly IDisplayClock displayClock;
    private readonly IPageScriptRegistry pageScriptRegistry;
    private readonly IStringLocalizer<DisplayFormatter> localizer;

    public RelativeTimeTagHelper(
        IDisplayFormatter displayFormatter,
        IDisplayClock displayClock,
        IPageScriptRegistry pageScriptRegistry,
        IStringLocalizer<DisplayFormatter> localizer)
    {
        ArgumentNullException.ThrowIfNull(displayFormatter);
        ArgumentNullException.ThrowIfNull(displayClock);
        ArgumentNullException.ThrowIfNull(pageScriptRegistry);
        ArgumentNullException.ThrowIfNull(localizer);

        this.displayFormatter = displayFormatter;
        this.displayClock = displayClock;
        this.pageScriptRegistry = pageScriptRegistry;
        this.localizer = localizer;
    }

    /// <summary>The instant the text describes.</summary>
    [HtmlAttributeName("relative-to")]
    public DateTimeOffset RelativeTo { get; set; }

    /// <summary>Text printed before the relative time, such as "Updated"; none when null or empty.</summary>
    [HtmlAttributeName("relative-prefix")]
    public string? RelativePrefix { get; set; }

    /// <inheritdoc />
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(output);

        output.TagName = "time";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.RemoveAll("relative-to");
        output.Attributes.RemoveAll("relative-prefix");

        var existingClass = output.Attributes.TryGetAttribute("class", out var classAttribute) ? classAttribute.Value?.ToString() : null;
        output.Attributes.SetAttribute("class", string.IsNullOrWhiteSpace(existingClass) ? ClassName : ClassName + " " + existingClass);
        output.Attributes.SetAttribute("datetime", displayFormatter.FormatIsoDateTime(RelativeTo));
        output.Attributes.SetAttribute("title", displayFormatter.FormatDateTime(RelativeTo));
        output.Attributes.SetAttribute("data-enhance", ScriptName);

        var phrases = RelativeTimePhrases.Create(localizer, displayFormatter.FormatDate(RelativeTo));
        foreach (var (name, value) in phrases.DataAttributes())
        {
            output.Attributes.SetAttribute(name, value);
        }

        var relativeText = displayFormatter.FormatRelativeTime(RelativeTo, displayClock.UtcNow);
        var encodedText = HtmlEncoder.Default.Encode(relativeText);
        if (string.IsNullOrEmpty(RelativePrefix))
        {
            output.Content.SetHtmlContent(encodedText);
        }
        else
        {
            var encodedPrefix = HtmlEncoder.Default.Encode(RelativePrefix);
            output.Content.SetHtmlContent(
                "<span class=\"" + PrefixClassName + "\">" + encodedPrefix + "</span> " + encodedText);
        }

        pageScriptRegistry.Require(ScriptName);
    }
}
