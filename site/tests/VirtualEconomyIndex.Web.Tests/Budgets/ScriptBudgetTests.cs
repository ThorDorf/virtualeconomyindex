using System.IO.Compression;
using System.Text.RegularExpressions;
using VirtualEconomyIndex.Web.Tests.Styles;

namespace VirtualEconomyIndex.Web.Tests.Budgets;

/// <summary>
/// Every script in <c>wwwroot/scripts/</c> states its budget on its first line and stays within it after gzip compression
/// (decision TECH-6; design document section 7). Passes when the folder holds no script.
/// </summary>
public sealed partial class ScriptBudgetTests
{
    public static TheoryData<string> ScriptFiles()
    {
        var data = new TheoryData<string>();
        foreach (var file in ScriptFilePaths())
        {
            data.Add(Path.GetFileName(file));
        }

        // xUnit needs at least one row; the empty name stands for "no script" and passes.
        if (data.Count == 0)
        {
            data.Add(string.Empty);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(ScriptFiles))]
    public void Script_states_its_budget_and_stays_within_it(string fileName)
    {
        if (fileName.Length == 0)
        {
            Assert.Empty(ScriptFilePaths());
            return;
        }

        var path = Path.Combine(ScriptsDirectory(), fileName);
        var firstLine = File.ReadLines(path).FirstOrDefault() ?? string.Empty;
        var match = BudgetComment().Match(firstLine);
        Assert.True(match.Success, $"{fileName}: the first line must be /* size-budget-bytes: N */, found \"{firstLine}\".");

        var budgetBytes = long.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
        var compressedBytes = CompressedLength(File.ReadAllBytes(path));
        Assert.True(compressedBytes <= budgetBytes, $"{fileName}: {compressedBytes} bytes after gzip compression, budget {budgetBytes}.");
    }

    [Fact]
    public void Compressed_length_is_measured_with_gzip()
    {
        var content = new byte[4096];

        var compressedBytes = CompressedLength(content);

        Assert.InRange(compressedBytes, 1, 100);
    }

    private static string ScriptsDirectory() =>
        Path.Combine(RepositoryPaths.SiteDirectory(), "src", "VirtualEconomyIndex.Web", "wwwroot", "scripts");

    private static string[] ScriptFilePaths() =>
        Directory.Exists(ScriptsDirectory())
            ? Directory.GetFiles(ScriptsDirectory(), "*.js").Order(StringComparer.Ordinal).ToArray()
            : [];

    private static long CompressedLength(byte[] content)
    {
        using var buffer = new MemoryStream();
        using (var gzip = new GZipStream(buffer, CompressionLevel.SmallestSize, leaveOpen: true))
        {
            gzip.Write(content);
        }

        return buffer.Length;
    }

    [GeneratedRegex(@"^/\* size-budget-bytes: (\d+) \*/")]
    private static partial Regex BudgetComment();
}
