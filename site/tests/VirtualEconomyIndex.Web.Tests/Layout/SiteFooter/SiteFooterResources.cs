using System.Xml.Linq;

namespace VirtualEconomyIndex.Web.Tests.Layout.SiteFooter;

/// <summary>Reads the footer resource file from the repository, so tests compare the page with the file.</summary>
internal static class SiteFooterResources
{
    public static Dictionary<string, string> Read()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "VirtualEconomyIndex.slnx")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        var path = Path.Combine(directory!.FullName, "src", "VirtualEconomyIndex.Web", "Resources", "Components", "SiteFooter", "SiteFooterViewComponent.resx");
        return XDocument.Load(path).Root!.Elements("data")
            .ToDictionary(element => element.Attribute("name")!.Value, element => element.Element("value")!.Value, StringComparer.Ordinal);
    }
}
