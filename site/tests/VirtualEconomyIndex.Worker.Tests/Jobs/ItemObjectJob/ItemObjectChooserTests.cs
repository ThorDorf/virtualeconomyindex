using Microsoft.Extensions.Configuration;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Worker.Jobs.ItemObjectJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ItemObjectJob;

/// <summary>The drawings and colours with the configuration that ships.</summary>
public sealed class ItemObjectChooserTests
{
    private static readonly string SourceFolder = FindSourceFolder();
    private static readonly int[] Widths = [256, 512];
    private static readonly ItemObjectJobOptions Shipped = new ConfigurationBuilder()
        .AddJsonFile(Path.Combine(SourceFolder, "VirtualEconomyIndex.Worker", "Configuration", "Worker.ItemObjectJob.json"))
        .Build()
        .GetSection(ItemObjectJobOptions.SectionName)
        .Get<ItemObjectJobOptions>()!;

    [Theory]
    [InlineData("osrs", null, "Adamant med helm", "object:helmet-green")]
    [InlineData("osrs", null, "Gilded full helm", "object:helmet-orange")]
    [InlineData("osrs", null, "Gold bar", "object:ingot-orange")]
    [InlineData("osrs", null, "Staff of water", "object:staff-blue")]
    [InlineData("osrs", null, "Dragon bones", "object:bone-red")]
    [InlineData("osrs", null, "Rune platebody", "object:armour-teal")]
    [InlineData("osrs", null, "Abyssal whip", "object:whip-violet")]
    [InlineData("osrs", null, "Dragon pickaxe", "object:pickaxe-red")]
    [InlineData("osrs", null, "Something nobody has a word for", "object:coins-gold")]
    [InlineData("poe", "divination-cards", "The Red Sword", "object:card-red")]
    [InlineData("poe", "essences", "Weeping Essence of Hatred", "object:crystal-red")]
    [InlineData("gw2", "crafting-materials", "Bolt of Gossamer", "object:cloth-")]
    [InlineData("gw2", "weapons", "Eternity", "object:sword-")]
    [InlineData("gw2", "weapons", "The Legend", "object:sword-")]
    [InlineData("gw2", "trophies-and-rare-materials", "Glob of Ectoplasm", "object:orb-")]
    [InlineData("gw2", "trophies-and-rare-materials", "Mystic Coin", "object:coin-gold")]
    [InlineData("gw2", "runes-sigils-and-upgrades", "Superior Rune of the Scholar", "object:rune-")]
    [InlineData("osrs", null, "Runite bolts", "object:bow-teal")]
    [InlineData("ffxiv", "furnishings", "Riviera Desk", "object:table-")]
    [InlineData("ffxiv", "furnishings", "Glade Floor Lamp", "object:lantern-")]
    [InlineData("ffxiv", "furnishings", "Something nobody has a word for", "object:chair-")]
    [InlineData("warframe", "mods", "Primed Flow", "object:card-")]
    [InlineData("warframe", "prime-parts", "Akjagara Prime Barrel", "object:gear-")]
    public void The_name_and_the_category_choose_the_drawing(string game, string? category, string name, string expected) =>
        Assert.StartsWith(expected, new ItemObjectChooser(Shipped).Choose(Shipped.Games[game], category, name), StringComparison.Ordinal);

    [Fact]
    public void The_same_name_always_gets_the_same_colour()
    {
        var first = new ItemObjectChooser(Shipped).Choose(Shipped.Games["osrs"], null, "Shark");
        Assert.Equal(first, new ItemObjectChooser(Shipped).Choose(Shipped.Games["osrs"], null, "Shark"));
    }

    [Fact]
    public void Every_drawing_the_configuration_can_choose_exists_in_both_sizes()
    {
        var chooser = new ItemObjectChooser(Shipped);
        var folder = Path.Combine(SourceFolder, "VirtualEconomyIndex.Web", "wwwroot", "images", "objects");
        var drawings = Shipped.ObjectWords.Keys
            .Concat(Shipped.Games.Values.SelectMany(game => game.CategoryObjects.Values.Concat(game.CategoryUsualObjects.Values).Concat(game.ObjectWords.Keys).Append(game.UsualObject)))
            .Distinct();
        var names = Shipped.ColourWords.Values.SelectMany(words => words).Append("Nameless").ToList();

        var missing = drawings
            .SelectMany(drawing => names.Select(name => chooser.Choose(new ItemObjectGame { UsualObject = drawing, CategoryObjects = { ["all"] = drawing } }, "all", name)))
            .Concat(Shipped.Colours.SelectMany(colour => drawings.Select(drawing => ItemDrawing.KeyOf(drawing, colour))))
            .Distinct()
            .SelectMany(key => Widths.Select(width => ItemDrawing.FileNameOf(key) + "-" + width + ".webp"))
            .Where(file => !File.Exists(Path.Combine(folder, file)))
            .ToList();

        Assert.Empty(missing);
    }

    [Fact]
    public void No_word_leads_to_two_drawings() =>
        Assert.Empty(Shipped.ObjectWords.Values.SelectMany(words => words).GroupBy(word => word).Where(group => group.Count() > 1).Select(group => group.Key));

    private static string FindSourceFolder()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "VirtualEconomyIndex.slnx")))
        {
            folder = folder.Parent;
        }

        return Path.Combine(folder?.FullName ?? throw new InvalidOperationException("The solution folder was not found."), "src");
    }
}
