using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Web.Pages.Items.Item;

namespace VirtualEconomyIndex.Web.Tests.Pages.Items.Item;

/// <summary>A list that names a version and a period leads to that version and that period.</summary>
public sealed class VersionPathTests
{
    [Theory]
    [InlineData("/cs2/items/ak-47-frontside-misty/", "Well-Worn", "well-worn", MoversWindowKeys.Days7, "/cs2/items/ak-47-frontside-misty/well-worn/?range=7-days")]
    [InlineData("/cs2/items/ak-47-frontside-misty/", "Well-Worn", "well-worn", null, "/cs2/items/ak-47-frontside-misty/well-worn/")]
    [InlineData("/osrs/items/amulet-of-fire/", "Standard", "standard", MoversWindowKeys.Hours24, "/osrs/items/amulet-of-fire/?range=24-hours")]
    [InlineData("/cs2/cases/kilowatt-case/", "Souvenir", "souvenir", MoversWindowKeys.Days30, "/cs2/cases/kilowatt-case/?range=30-days")]
    public void LeadsToTheVersionAndThePeriod(string pagePath, string label, string slug, string? windowKey, string expected) =>
        Assert.Equal(expected, ItemPageBodyBuilder.VersionPath(pagePath, label, slug, windowKey));

    [Theory]
    [InlineData(MoversWindowKeys.Hours24)]
    [InlineData(MoversWindowKeys.Days7)]
    [InlineData(MoversWindowKeys.Days30)]
    public void EveryPeriodOfTheListsOpensAnItemPage(string windowKey) =>
        Assert.True(ItemPageContextFactory.TryParseItemRange(windowKey, out _));
}
