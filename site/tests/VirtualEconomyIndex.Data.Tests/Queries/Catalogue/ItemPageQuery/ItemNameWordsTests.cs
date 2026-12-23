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

    [Theory]
    [InlineData("""{"cardName":"Dark Magician Girl (Starlight Rare)"}""", "Dark Magician Girl")]
    [InlineData("""{"cardName":"Dark Magician Girl"}""", "Dark Magician Girl")]
    [InlineData("""{"weapon":"AK-47"}""", "Item MFC-000")]
    [InlineData("{broken", "Item MFC-000")]
    [InlineData(null, "Item MFC-000")]
    public void ATradingCardIsComparedByItsNameWithoutEditionAndNumber(string? attributesJson, string expected) =>
        Assert.Equal(expected, ItemNameWords.NameOf("Item MFC-000", attributesJson));
}
