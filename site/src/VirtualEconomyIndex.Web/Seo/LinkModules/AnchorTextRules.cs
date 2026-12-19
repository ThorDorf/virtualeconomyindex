using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Seo.LinkModules;

/// <summary>Refuses empty anchors, the forbidden anchors of playbook 6.4 and a bare price.</summary>
public sealed partial class AnchorTextRules(IOptions<LinkModuleOptions> options)
{
    private readonly HashSet<string> forbiddenTexts = new(
        options.Value.ForbiddenAnchorTexts.Select(text => text.Trim()),
        StringComparer.OrdinalIgnoreCase);

    public bool IsAcceptable(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        string trimmed = text.Trim();
        return !forbiddenTexts.Contains(trimmed) && !BarePrice().IsMatch(trimmed);
    }

    [GeneratedRegex(@"^\$?[\d.,]+$")]
    private static partial Regex BarePrice();
}
