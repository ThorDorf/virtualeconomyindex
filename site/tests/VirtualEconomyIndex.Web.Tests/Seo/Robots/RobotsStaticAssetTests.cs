using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Robots;

namespace VirtualEconomyIndex.Web.Tests.Seo.Robots;

/// <summary>
/// Every stylesheet and script is served with a version query (<c>/styles/site.css?v=…</c>), which the parameter rule
/// <c>Disallow: /*?</c> would block. The shipped fragment must allow the asset folders, so crawlers can render the pages.
/// Rules are evaluated the way Google documents it: the longest matching rule wins, and on a tie <c>Allow</c> wins.
/// </summary>
public sealed class RobotsStaticAssetTests
{
    [Theory]
    [InlineData("/styles/site.css?v=abc123")]
    [InlineData("/scripts/theme.js?v=abc123")]
    [InlineData("/images/logo.svg?v=abc123")]
    [InlineData("/fonts/inter.woff2?v=abc123")]
    public void Versioned_static_assets_are_allowed_for_every_crawler(string path)
    {
        var rules = ReadRulesOfTheFirstGroup(CreateWriterFromShippedFragment().Write());

        Assert.True(IsAllowed(rules, path), $"{path} is blocked by robots.txt");
    }

    [Theory]
    [InlineData("/search/?q=case")]
    [InlineData("/cs2/cases/?sort=price")]
    public void Other_query_strings_stay_disallowed(string path)
    {
        var rules = ReadRulesOfTheFirstGroup(CreateWriterFromShippedFragment().Write());

        Assert.False(IsAllowed(rules, path), $"{path} is allowed by robots.txt");
    }

    private static RobotsFileWriter CreateWriterFromShippedFragment()
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Web.SeoRobots.json"), optional: false)
            .Build();
        var robotsOptions = configuration.GetSection(RobotsOptions.SectionName).Get<RobotsOptions>()!;
        var seoOptions = Options.Create(new SeoOptions { PublicOrigin = "https://virtualeconomyindex.com" });
        return new RobotsFileWriter(Options.Create(robotsOptions), seoOptions, new AbsoluteUrlBuilder(seoOptions));
    }

    private static List<(bool Allow, string Pattern)> ReadRulesOfTheFirstGroup(string robotsText)
    {
        var rules = new List<(bool Allow, string Pattern)>();
        foreach (var line in robotsText.Split('\n').Skip(2))
        {
            if (line.Length == 0)
            {
                break;
            }

            if (line.StartsWith("Allow: ", StringComparison.Ordinal))
            {
                rules.Add((true, line["Allow: ".Length..]));
            }
            else if (line.StartsWith("Disallow: ", StringComparison.Ordinal))
            {
                rules.Add((false, line["Disallow: ".Length..]));
            }
        }

        return rules;
    }

    private static bool IsAllowed(List<(bool Allow, string Pattern)> rules, string path)
    {
        var matching = rules.Where(rule => Matches(rule.Pattern, path)).ToList();
        if (matching.Count == 0)
        {
            return true;
        }

        var longest = matching.Max(rule => rule.Pattern.Length);
        return matching.Where(rule => rule.Pattern.Length == longest).Any(rule => rule.Allow);
    }

    private static bool Matches(string pattern, string path)
    {
        var expression = "^" + System.Text.RegularExpressions.Regex.Escape(pattern).Replace("\\*", ".*", StringComparison.Ordinal);
        if (expression.EndsWith("\\$", StringComparison.Ordinal))
        {
            expression = expression[..^2] + "$";
        }

        return System.Text.RegularExpressions.Regex.IsMatch(path, expression);
    }
}
