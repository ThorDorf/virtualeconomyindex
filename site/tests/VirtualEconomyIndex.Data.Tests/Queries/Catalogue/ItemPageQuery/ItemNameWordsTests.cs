using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Data.Tests.Queries.Catalogue;

public sealed class ItemNameWordsTests
{
    [Theory]
    [InlineData("Prayer potion(4)", "Prayer,potion")]
    [InlineData("Karil's leathertop 100", "Karil's,leathertop")]
    [InlineData("AK-47 | Redline", "Redline")]
    [InlineData("Dragon dragon bones", "Dragon,bones")]
    [InlineData("Umbreon VMAX (Alternate Art Secret) 215/203 Evolving Skies", "Umbreon,VMAX,Alternate,Art")]
    [InlineData("100% of_it", "")]
    public void KeepsTheFirstFourDifferentWordsWithoutPatternCharacters(string name, string expected) =>
        Assert.Equal(expected, string.Join(',', ItemNameWords.Read(name)));
}
