using System.Globalization;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace VirtualEconomyIndex.Web.Features.Content.FrontMatter;

/// <summary>
/// Reads a content file: the front matter is the block between the first two lines that are exactly <c>---</c>, the
/// body is everything after the second one. Absent keys are tolerated (the validator judges them); an unknown key, an
/// unknown enumeration value, a wrong value shape or a bad date throws <see cref="ContentFormatException"/>.
/// </summary>
public sealed class ContentFileParser : IContentFileParser
{
    private const string Delimiter = "---";
    private const string DateFormat = "yyyy-MM-dd";

    private static readonly HashSet<string> KnownKeys = new(StringComparer.Ordinal)
    {
        "title", "working-title", "slug", "description", "type", "status", "game", "author", "reviewer", "reviewed",
        "published", "updated", "takeaways", "related-tools", "related-items", "related-terms", "sources",
        "disclosure", "machine-assisted", "term", "short-definition", "marketplace", "metric", "changelog",
    };

    public ContentFile Parse(string fileText)
    {
        ArgumentNullException.ThrowIfNull(fileText);

        var (frontMatterText, body) = Split(fileText);
        var root = ReadMapping(frontMatterText);
        var values = new Dictionary<string, YamlNode>(StringComparer.Ordinal);
        foreach (var entry in root.Children)
        {
            var key = (entry.Key as YamlScalarNode)?.Value ?? string.Empty;
            if (!KnownKeys.Contains(key))
            {
                throw new ContentFormatException(key, "unknown key.");
            }

            values[key] = entry.Value;
        }

        var frontMatter = new ContentFrontMatter
        {
            Title = ReadString(values, "title") ?? string.Empty,
            WorkingTitle = ReadString(values, "working-title"),
            Slug = ReadString(values, "slug") ?? string.Empty,
            Description = ReadString(values, "description") ?? string.Empty,
            Type = ReadRequiredEnumeration<ContentFileType>(values, "type"),
            Status = ReadRequiredEnumeration<ContentStatus>(values, "status"),
            Game = ReadEnumeration<ContentGame>(values, "game"),
            Author = ReadString(values, "author"),
            Reviewer = ReadString(values, "reviewer"),
            Reviewed = ReadDate(values, "reviewed"),
            Published = ReadDate(values, "published"),
            Updated = ReadDate(values, "updated"),
            Takeaways = ReadStringList(values, "takeaways"),
            RelatedTools = ReadStringList(values, "related-tools"),
            RelatedItems = ReadStringList(values, "related-items"),
            RelatedTerms = ReadStringList(values, "related-terms"),
            Sources = ReadSources(values),
            Disclosure = ReadEnumeration<ContentDisclosure>(values, "disclosure"),
            MachineAssisted = ReadBoolean(values, "machine-assisted"),
            Term = ReadString(values, "term"),
            ShortDefinition = ReadString(values, "short-definition"),
            Marketplace = ReadString(values, "marketplace"),
            Metric = ReadString(values, "metric"),
            Changelog = ReadChangelog(values),
        };
        return new ContentFile(frontMatter, body);
    }

    private static (string FrontMatter, string Body) Split(string fileText)
    {
        var text = fileText.Length > 0 && fileText[0] == '\uFEFF' ? fileText[1..] : fileText;
        var position = 0;
        var openingEnd = -1;
        while (position <= text.Length)
        {
            var lineEnd = text.IndexOf('\n', position);
            var nextPosition = lineEnd < 0 ? text.Length + 1 : lineEnd + 1;
            var line = lineEnd < 0 ? text[position..] : text[position..lineEnd];
            if (line.EndsWith('\r'))
            {
                line = line[..^1];
            }

            if (string.Equals(line, Delimiter, StringComparison.Ordinal))
            {
                if (openingEnd < 0)
                {
                    if (position != 0)
                    {
                        break;
                    }

                    openingEnd = Math.Min(nextPosition, text.Length);
                }
                else
                {
                    return (text[openingEnd..position], text[Math.Min(nextPosition, text.Length)..]);
                }
            }
            else if (openingEnd < 0)
            {
                break;
            }

            position = nextPosition;
        }

        throw new ContentFormatException(
            "The file does not start with a front matter block between two lines that are exactly '---'.");
    }

    private static YamlMappingNode ReadMapping(string frontMatterText)
    {
        try
        {
            var stream = new YamlStream();
            stream.Load(new StringReader(frontMatterText));
            if (stream.Documents.Count == 1 && stream.Documents[0].RootNode is YamlMappingNode mapping)
            {
                return mapping;
            }
        }
        catch (YamlException exception)
        {
            throw new ContentFormatException($"The front matter is not valid YAML: {exception.Message}", exception);
        }
        catch (ArgumentException exception)
        {
            throw new ContentFormatException($"The front matter is not valid YAML: {exception.Message}", exception);
        }

        throw new ContentFormatException("The front matter is not a YAML mapping of keys to values.");
    }

    private static string? ReadScalar(YamlNode node, string key)
    {
        if (node is not YamlScalarNode scalar)
        {
            throw new ContentFormatException(key, "a single value is expected.");
        }

        var value = scalar.Value?.Trim();
        return string.IsNullOrEmpty(value) ? null : value;
    }

    private static string? ReadString(Dictionary<string, YamlNode> values, string key) =>
        values.TryGetValue(key, out var node) ? ReadScalar(node, key) : null;

    private static TEnumeration? ReadEnumeration<TEnumeration>(Dictionary<string, YamlNode> values, string key)
        where TEnumeration : struct, Enum
    {
        var text = ReadString(values, key);
        if (text is null)
        {
            return null;
        }

        foreach (var candidate in Enum.GetValues<TEnumeration>())
        {
            if (string.Equals(candidate.ToString(), text.Replace("-", string.Empty, StringComparison.Ordinal), StringComparison.OrdinalIgnoreCase))
            {
                return candidate;
            }
        }

        var allowed = string.Join(", ", Enum.GetNames<TEnumeration>().Select(name => name.ToLowerInvariant()));
        throw new ContentFormatException(key, $"unknown value '{text}'; expected one of {allowed}.");
    }

    private static TEnumeration ReadRequiredEnumeration<TEnumeration>(Dictionary<string, YamlNode> values, string key)
        where TEnumeration : struct, Enum =>
        ReadEnumeration<TEnumeration>(values, key) ?? throw new ContentFormatException(key, "the key is required.");

    private static DateOnly? ReadDate(Dictionary<string, YamlNode> values, string key)
    {
        var text = ReadString(values, key);
        return text is null ? null : ParseDate(text, key);
    }

    private static DateOnly ParseDate(string text, string key) =>
        DateOnly.TryParseExact(text, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : throw new ContentFormatException(key, $"'{text}' is not a date of the form {DateFormat}.");

    private static bool ReadBoolean(Dictionary<string, YamlNode> values, string key)
    {
        var text = ReadString(values, key);
        if (text is null)
        {
            return false;
        }

        return text switch
        {
            "true" => true,
            "false" => false,
            _ => throw new ContentFormatException(key, $"'{text}' is not true or false."),
        };
    }

    private static List<string> ReadStringList(Dictionary<string, YamlNode> values, string key)
    {
        var result = new List<string>();
        foreach (var item in ReadSequence(values, key))
        {
            result.Add(ReadScalar(item, key) ?? throw new ContentFormatException(key, "an entry is empty."));
        }

        return result;
    }

    private static IEnumerable<YamlNode> ReadSequence(Dictionary<string, YamlNode> values, string key)
    {
        if (!values.TryGetValue(key, out var node))
        {
            return [];
        }

        return node switch
        {
            YamlSequenceNode sequence => sequence.Children,
            YamlScalarNode { Value: null or "" } => [],
            _ => throw new ContentFormatException(key, "a list is expected."),
        };
    }

    private static List<ContentSource> ReadSources(Dictionary<string, YamlNode> values)
    {
        var result = new List<ContentSource>();
        foreach (var item in ReadSequence(values, "sources"))
        {
            var entry = ReadEntry(item, "sources", "title", "url");
            result.Add(new ContentSource(entry["title"], entry["url"]));
        }

        return result;
    }

    private static List<ContentChangelogEntry> ReadChangelog(Dictionary<string, YamlNode> values)
    {
        var result = new List<ContentChangelogEntry>();
        foreach (var item in ReadSequence(values, "changelog"))
        {
            var entry = ReadEntry(item, "changelog", "date", "change");
            result.Add(new ContentChangelogEntry(ParseDate(entry["date"], "changelog.date"), entry["change"]));
        }

        return result;
    }

    private static Dictionary<string, string> ReadEntry(YamlNode item, string key, params string[] fieldNames)
    {
        if (item is not YamlMappingNode mapping)
        {
            throw new ContentFormatException(key, $"each entry needs {string.Join(" and ", fieldNames)}.");
        }

        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var field in mapping.Children)
        {
            var fieldName = (field.Key as YamlScalarNode)?.Value ?? string.Empty;
            if (!fieldNames.Contains(fieldName, StringComparer.Ordinal))
            {
                throw new ContentFormatException($"{key}.{fieldName}", "unknown key.");
            }

            result[fieldName] = ReadScalar(field.Value, $"{key}.{fieldName}") ?? string.Empty;
        }

        foreach (var fieldName in fieldNames)
        {
            if (!result.TryGetValue(fieldName, out var value) || value.Length == 0)
            {
                throw new ContentFormatException($"{key}.{fieldName}", "the key is required.");
            }
        }

        return result;
    }
}
