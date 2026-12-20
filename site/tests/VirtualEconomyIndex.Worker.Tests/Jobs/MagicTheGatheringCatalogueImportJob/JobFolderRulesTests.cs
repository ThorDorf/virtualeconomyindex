using System.Runtime.CompilerServices;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.MagicTheGatheringCatalogueImportJob;

public sealed class JobFolderRulesTests
{
    [Fact]
    public void TheJobFolderHasNoDeleteStatementAndNoSlugUpdateOfAnExistingRow()
    {
        var folder = Path.GetFullPath(Path.Combine(
            Path.GetDirectoryName(ThisFile())!, "..", "..", "..", "..", "src", "VirtualEconomyIndex.Worker", "Jobs", "MagicTheGatheringCatalogueImportJob"));
        var sources = Directory.GetFiles(folder, "*.cs").ToList();
        Assert.NotEmpty(sources);

        foreach (var source in sources)
        {
            var text = File.ReadAllText(source);
            Assert.DoesNotContain("DELETE", text, StringComparison.Ordinal);
            Assert.DoesNotContain("ExecuteDelete", text, StringComparison.Ordinal);
            Assert.DoesNotContain(".Remove(", text, StringComparison.Ordinal);
            Assert.DoesNotContain("SetProperty(item => item.Slug", text, StringComparison.Ordinal);
            Assert.DoesNotContain("SetProperty(variant => variant.Slug", text, StringComparison.Ordinal);
        }
    }

    private static string ThisFile([CallerFilePath] string path = "") => path;
}
