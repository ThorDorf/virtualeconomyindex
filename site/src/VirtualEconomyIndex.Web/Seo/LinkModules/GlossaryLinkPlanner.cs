using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Seo.LinkModules;

/// <summary>Plans which first occurrences of glossary terms in a text become links (playbook 6.4, last bullet).</summary>
public sealed class GlossaryLinkPlanner(IOptions<LinkModuleOptions> options)
{
    public IReadOnlyList<GlossaryLinkMatch> Plan(string plainText, IReadOnlyList<GlossaryTermLink> terms, string currentPath)
    {
        ArgumentNullException.ThrowIfNull(plainText);
        ArgumentNullException.ThrowIfNull(terms);
        ArgumentNullException.ThrowIfNull(currentPath);

        List<GlossaryLinkMatch> accepted = [];
        int limit = options.Value.MaximumGlossaryLinksPerPage;
        foreach (GlossaryTermLink term in terms
            .Where(candidate => !string.IsNullOrWhiteSpace(candidate.Term)
                && !string.Equals(candidate.Path, currentPath, StringComparison.Ordinal))
            .OrderByDescending(candidate => candidate.Term.Length)
            .ThenBy(candidate => candidate.Term, StringComparer.Ordinal))
        {
            if (accepted.Count >= limit)
            {
                break;
            }

            Match match = Regex.Match(
                plainText,
                $@"(?<![\p{{L}}\p{{N}}_]){Regex.Escape(term.Term.Trim())}(?![\p{{L}}\p{{N}}_])",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
                TimeSpan.FromSeconds(1));
            if (!match.Success)
            {
                continue;
            }

            bool overlaps = accepted.Any(existing => match.Index < existing.Start + existing.Length && existing.Start < match.Index + match.Length);
            if (!overlaps)
            {
                accepted.Add(new GlossaryLinkMatch(match.Index, match.Length, term.Path));
            }
        }

        return accepted.OrderBy(match => match.Start).ToList();
    }
}
