using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Localization;

namespace VirtualEconomyIndex.Web.Seo.Patterns;

public sealed partial class PagePatternBuilder : IPagePatternBuilder
{
    private const int FirstPageNumber = 1;
    private static readonly char[] TrailingSeparators = [' ', '|', ',', ':', ';', '-', '(', '.'];

    private readonly IStringLocalizer<PagePatternBuilder> localizer;

    public PagePatternBuilder(IStringLocalizer<PagePatternBuilder> localizer)
    {
        this.localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
    }

    public string BuildTitle(PagePatternType type, IReadOnlyDictionary<string, string> values, int pageNumber = 1)
    {
        ArgumentNullException.ThrowIfNull(values);
        var pageSuffix = BuildPageSuffix(pageNumber);

        var titlePattern = Pattern(type, "Title", values);
        var title = Render(titlePattern, values);
        if (title.Length + pageSuffix.Length <= PatternLengthLimits.TitleMaximum)
        {
            return AppendBrand(title + pageSuffix);
        }

        var withoutGameTag = Render(Pattern(type, "TitleWithoutGameTag", values), values);
        if (withoutGameTag.Length + pageSuffix.Length <= PatternLengthLimits.TitleMaximum)
        {
            return AppendBrand(withoutGameTag + pageSuffix);
        }

        var shortestPattern = Pattern(type, "TitleShortest", values);
        var shortest = Render(shortestPattern, values);
        if (shortest.Length + pageSuffix.Length <= PatternLengthLimits.TitleMaximum)
        {
            return AppendBrand(shortest + pageSuffix);
        }

        // Long names differ in their last words, such as the event of a sticker, so the words around the name go before the name is cut.
        foreach (var part in new[] { "TitleNameAndPrice", "TitleNameOnly" })
        {
            if (localizer[type + "." + part] is { ResourceNotFound: false } ofName
                && Render(ofName.Value, values) is var nameTitle
                && nameTitle.Length + pageSuffix.Length <= PatternLengthLimits.TitleMaximum)
            {
                return AppendBrand(nameTitle + pageSuffix);
            }
        }

        var shortened = new Dictionary<string, string>(values);
        var tokens = TokenNames(shortestPattern);
        while (shortest.Length + pageSuffix.Length > PatternLengthLimits.TitleMaximum)
        {
            var longestToken = tokens
                .Where(token => shortened[token].Length > 1)
                .OrderByDescending(token => shortened[token].Length)
                .FirstOrDefault();
            if (longestToken is null)
            {
                break;
            }

            shortened[longestToken] = CutLastWord(shortened[longestToken]);
            shortest = Render(shortestPattern, shortened);
        }

        return AppendBrand(shortest + pageSuffix);
    }

    public string FinishHandWrittenTitle(string title, int pageNumber = 1)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        return AppendBrand(title + BuildPageSuffix(pageNumber));
    }

    public string BuildDescription(PagePatternType type, IReadOnlyDictionary<string, string> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        var description = Render(Pattern(type, "Description", values), values);
        if (description.Length < PatternLengthLimits.DescriptionMinimum)
        {
            description = description + " " + Pattern(type, "DescriptionExtension", values);
        }

        if (description.Length <= PatternLengthLimits.DescriptionMaximum)
        {
            return description;
        }

        var cutIndex = description.LastIndexOf(' ', PatternLengthLimits.DescriptionCutLength);
        var prefix = cutIndex > 0 ? description[..cutIndex] : description[..PatternLengthLimits.DescriptionCutLength];
        return prefix.TrimEnd(TrailingSeparators) + ".";
    }

    public string BuildHeading(PagePatternType type, IReadOnlyDictionary<string, string> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        return Render(Pattern(type, "Heading", values), values);
    }

    private string BuildPageSuffix(int pageNumber)
    {
        if (pageNumber <= FirstPageNumber)
        {
            return string.Empty;
        }

        return Render(Resource("PageSuffix"), new Dictionary<string, string>
        {
            ["pageNumber"] = pageNumber.ToString(CultureInfo.InvariantCulture),
        });
    }

    private string AppendBrand(string title)
    {
        var withBrand = title + Resource("BrandSuffix");
        return withBrand.Length <= PatternLengthLimits.TitleMaximum ? withBrand : title;
    }

    /// <summary>The wording of the game named by the <c>gameTag</c> value (<c>Item.Title.Magic</c>) where the game has its own, else the shared one. A <c>wording</c> value, such as that of sealed products (<c>Item.Title.Magic.Sealed</c>), comes before both.</summary>
    private string Pattern(PagePatternType type, string part, IReadOnlyDictionary<string, string> values)
    {
        var key = type + "." + part;
        if (values.TryGetValue("wording", out var wording) && localizer[key + "." + wording] is { ResourceNotFound: false } ofWording)
        {
            return ofWording.Value;
        }

        return values.TryGetValue("gameTag", out var gameTag) && localizer[key + "." + gameTag] is { ResourceNotFound: false } ofGame
            ? ofGame.Value
            : Resource(key);
    }

    private string Resource(string key)
    {
        var localized = localizer[key];
        if (localized.ResourceNotFound)
        {
            throw new InvalidOperationException($"The resource '{key}' is missing from PagePatternBuilder.resx.");
        }

        return localized.Value;
    }

    private static string Render(string pattern, IReadOnlyDictionary<string, string> values)
    {
        // "Yu-Gi-Oh! Tokens" already starts with the name of its game, which the pattern would put in front once more.
        if (values.TryGetValue("gameTag", out var gameTag)
            && values.TryGetValue("weapon", out var name)
            && name.StartsWith(gameTag + " ", StringComparison.Ordinal))
        {
            pattern = pattern.Replace("{gameTag} {weapon}", "{weapon}", StringComparison.Ordinal);
        }

        return TokenExpression().Replace(pattern, match =>
        {
            var token = match.Groups[1].Value;
            if (!values.TryGetValue(token, out var value))
            {
                throw new KeyNotFoundException($"The pattern token '{token}' has no value.");
            }

            return value;
        });
    }

    private static List<string> TokenNames(string pattern) =>
        TokenExpression().Matches(pattern).Select(match => match.Groups[1].Value).Distinct().ToList();

    private static string CutLastWord(string value)
    {
        var lastSpace = value.LastIndexOf(' ');
        if (lastSpace <= 0)
        {
            return value[..^1];
        }

        var cut = value[..lastSpace].TrimEnd(TrailingSeparators);
        return cut.Length == 0 ? value[..lastSpace] : cut;
    }

    [GeneratedRegex(@"\{([A-Za-z]+)\}")]
    private static partial Regex TokenExpression();
}
