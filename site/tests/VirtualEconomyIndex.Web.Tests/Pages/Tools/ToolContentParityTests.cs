using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace VirtualEconomyIndex.Web.Tests.Pages.Tools;

/// <summary>The title and description of a tool page are those of its text in <c>content/tools/</c>.</summary>
public sealed class ToolContentParityTests
{
    [Theory]
    [InlineData("steam-fee-calculator", "SteamFeeCalculator")]
    [InlineData("profit-calculator", "ProfitCalculator")]
    [InlineData("case-expected-value", "CaseExpectedValue")]
    [InlineData("float-ranges", "FloatRanges")]
    [InlineData("inventory-value", "InventoryValue")]
    public void The_title_and_description_match_the_content_file(string slug, string pageName)
    {
        var root = FindRepositoryFolder();
        var content = File.ReadAllText(Path.Combine(root, "content", "tools", slug + ".md")).ReplaceLineEndings("\n");
        var resources = XDocument.Load(Path.Combine(root, "site", "src", "VirtualEconomyIndex.Web", "Resources", "Pages", "Tools", pageName, pageName + "Model.resx"))
            .Root!.Elements("data")
            .ToDictionary(entry => entry.Attribute("name")!.Value, entry => entry.Element("value")!.Value.ReplaceLineEndings("\n"));

        Assert.Equal(FrontMatter(content, "title"), resources["Title"]);
        Assert.Equal(FrontMatter(content, "description"), resources["Description"]);
    }

    private static string FrontMatter(string content, string key) =>
        Regex.Match(content, $"^{key}: \"?(.+?)\"?$", RegexOptions.Multiline).Groups[1].Value;

    private static string FindRepositoryFolder()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !Directory.Exists(Path.Combine(folder.FullName, "content", "tools")))
        {
            folder = folder.Parent;
        }

        return folder?.FullName ?? throw new InvalidOperationException("The folder content/tools was not found.");
    }
}
