using Microsoft.Extensions.Configuration;
using VirtualEconomyIndex.Worker.Jobs.OldSchoolRuneScapeHistoryImportJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.OldSchoolRuneScape;

public sealed class ListedItemNamesTests
{
    [Fact]
    public void The_items_and_materials_of_training_methods_are_listed_items_too()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Lists:prayer:Items:0:Name"] = "Dragon bones",
            ["Lists:prayer:Items:0:Experience"] = "72",
            ["Lists:prayer:Methods:heads:SourceUrl"] = "https://example.org/",
            ["Lists:prayer:Methods:heads:Groups:0:Items:0:Name"] = "Ensouled dragon head",
            ["Lists:prayer:Methods:heads:Groups:0:Materials:0:Name"] = "Soul rune",
            ["Lists:runes:Items:0:Name"] = "Soul rune",
            ["Other:Items:0:Name"] = "Not listed",
        }).Build();

        var names = ListedItemNames.ReadAsJson(configuration, "Lists");

        Assert.Equal(["Dragon bones", "Ensouled dragon head", "Soul rune"], System.Text.Json.JsonSerializer.Deserialize<string[]>(names)!.Order());
        Assert.Equal("[]", ListedItemNames.ReadAsJson(configuration, "Missing"));
    }
}
