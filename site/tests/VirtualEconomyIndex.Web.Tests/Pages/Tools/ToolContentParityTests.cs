using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace VirtualEconomyIndex.Web.Tests.Pages.Tools;

/// <summary>The texts of a tool page are those of its published file in <c>content/tools/</c>.</summary>
public sealed partial class ToolContentParityTests
{
    [Theory]
    [InlineData("steam-fee-calculator", "SteamFeeCalculator")]
    [InlineData("profit-calculator", "ProfitCalculator")]
    [InlineData("case-expected-value", "CaseExpectedValue")]
    [InlineData("float-ranges", "FloatRanges")]
    [InlineData("inventory-value", "InventoryValue")]
    public void The_resource_texts_match_the_content_file(string slug, string pageName)
    {
        var root = FindRepositoryFolder();
        var content = File.ReadAllText(Path.Combine(root, "content", "tools", slug + ".md")).ReplaceLineEndings("\n");
        var resources = XDocument.Load(Path.Combine(root, "site", "src", "VirtualEconomyIndex.Web", "Resources", "Pages", "Tools", pageName, pageName + "Model.resx"))
            .Root!.Elements("data")
            .ToDictionary(entry => entry.Attribute("name")!.Value, entry => entry.Element("value")!.Value.ReplaceLineEndings("\n"));

        Assert.Equal(FrontMatter(content, "title"), resources["Title"]);
        Assert.Equal(FrontMatter(content, "description"), resources["Description"]);

        var body = PlainText(content);
        Assert.Equal(Lines(Section(body, "## Worked example\n", "\n## ")), resources["WorkedExample"]);

        var questions = Section(body, "## Questions and answers\n", "\n## ").Split("\n### ").Skip(1).ToList();
        Assert.NotEmpty(questions);
        for (var index = 0; index < questions.Count; index++)
        {
            var parts = questions[index].Split('\n', 2);
            Assert.Equal(parts[0].Trim(), resources[$"Question{index + 1}"]);
            Assert.Equal(Lines(parts[1]), resources[$"Answer{index + 1}"]);
        }

        Assert.False(resources.ContainsKey($"Question{questions.Count + 1}"));
    }

    private static string FrontMatter(string content, string key) =>
        Regex.Match(content, $"^{key}: \"?(.+?)\"?$", RegexOptions.Multiline).Groups[1].Value;

    private static string Section(string body, string heading, string end)
    {
        var start = body.IndexOf(heading, StringComparison.Ordinal) + heading.Length;
        var stop = body.IndexOf(end, start, StringComparison.Ordinal);
        return "\n" + (stop < 0 ? body[start..] : body[start..stop]);
    }

    private static string Lines(string text) =>
        string.Join('\n', text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

    private static string PlainText(string markdown) => Bold().Replace(Link().Replace(markdown, "$1"), "$1");

    private static string FindRepositoryFolder()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !Directory.Exists(Path.Combine(folder.FullName, "content", "tools")))
        {
            folder = folder.Parent;
        }

        return folder?.FullName ?? throw new InvalidOperationException("The folder content/tools was not found.");
    }

    [GeneratedRegex(@"\[([^\]]+)\]\([^)]+\)")]
    private static partial Regex Link();

    [GeneratedRegex(@"\*\*([^*]+)\*\*")]
    private static partial Regex Bold();
}
