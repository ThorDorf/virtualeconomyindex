using System.Text;
using YamlDotNet.Core;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace VirtualEconomyIndex.Worker.Jobs.ContentMetadataImportJob;

/// <summary>Cuts the YAML block between the first two <c>---</c> lines off a Markdown file and reads it. The body is never returned.</summary>
public static class ContentFrontMatterReader
{
    private const string Delimiter = "---";

    private static readonly IDeserializer Deserializer = new DeserializerBuilder()
        .WithNamingConvention(HyphenatedNamingConvention.Instance)
        .IgnoreUnmatchedProperties()
        .Build();

    /// <summary>Reads the front matter of the file's bytes (UTF-8, with or without a byte order mark).</summary>
    /// <returns>The front matter, or <c>null</c> with <paramref name="problem"/> set when the block is missing, not closed, empty or not valid YAML.</returns>
    public static ContentFrontMatter? Read(ReadOnlySpan<byte> fileBytes, out string? problem)
    {
        var text = new UTF8Encoding(false).GetString(fileBytes).TrimStart('\uFEFF');
        using var reader = new StringReader(text);

        var firstLine = reader.ReadLine();
        if (firstLine is null || firstLine.TrimEnd() != Delimiter)
        {
            problem = "The file does not start with a front matter block (a line of three hyphens).";
            return null;
        }

        var block = new StringBuilder();
        var isClosed = false;
        while (reader.ReadLine() is { } line)
        {
            if (line.TrimEnd() == Delimiter)
            {
                isClosed = true;
                break;
            }

            block.AppendLine(line);
        }

        if (!isClosed)
        {
            problem = "The front matter block is not closed by a second line of three hyphens.";
            return null;
        }

        try
        {
            var frontMatter = Deserializer.Deserialize<ContentFrontMatter?>(block.ToString());
            if (frontMatter is null)
            {
                problem = "The front matter block is empty.";
                return null;
            }

            problem = null;
            return frontMatter;
        }
        catch (YamlException exception)
        {
            problem = $"The front matter is not valid: {exception.Message}";
            return null;
        }
    }
}
