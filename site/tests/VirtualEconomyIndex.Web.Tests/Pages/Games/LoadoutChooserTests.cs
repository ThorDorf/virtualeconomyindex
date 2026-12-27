using VirtualEconomyIndex.Web.Pages.Games.Loadout;

namespace VirtualEconomyIndex.Web.Tests.Pages.Games;

public sealed class LoadoutChooserTests
{
    private const string Colour = "red";
    private static readonly Dictionary<string, string> NothingKept = [];

    [Theory]
    [InlineData(10)]
    [InlineData(100)]
    [InlineData(1000)]
    public void The_prices_together_stay_within_the_budget(int budget)
    {
        var loadout = LoadoutChooser.Choose(Offers(), Colour, budget, NothingKept, Options());

        Assert.NotNull(loadout);
        Assert.InRange(loadout.OfType<LoadoutOffer>().Sum(offer => offer.Price), 0.01m, budget);
        Assert.NotNull(loadout[0]);
    }

    [Fact]
    public void A_kept_skin_stays_and_the_rest_makes_room_for_it()
    {
        var kept = new Dictionary<string, string> { ["knife"] = "knife-dear" };

        var loadout = LoadoutChooser.Choose(Offers(), Colour, 100, kept, Options());

        Assert.NotNull(loadout);
        Assert.Equal("knife-dear", loadout[1]?.Skin.Slug);
        Assert.InRange(loadout.OfType<LoadoutOffer>().Sum(offer => offer.Price), 0.01m, 100m);
        Assert.Null(LoadoutChooser.Choose(Offers(), Colour, 90, kept, Options()));
    }

    private static List<LoadoutOffer> Offers() =>
    [
        Offer("rifle", "rifle-cheap", 0.4, 3),
        Offer("rifle", "rifle-dear", 1, 9999),
        Offer("knife", "knife-cheap", 0.5, 6001),
        Offer("knife", "knife-dear", 1, 9500),
    ];

    private static LoadoutOffer Offer(string slot, string slug, double match, int cents) =>
        new(new LoadoutSkin(slug, slot, new Dictionary<string, double> { [Colour] = match }), slot, slug, string.Empty, cents, "/", "picture");

    private static LoadoutOptions Options()
    {
        var options = new LoadoutOptions { MatchWeight = 4, BudgetSteps = 400 };
        options.Slots.Add(new LoadoutSlotOptions { Key = "rifle", PriceWeight = 0.5 });
        options.Slots.Add(new LoadoutSlotOptions { Key = "knife", PriceWeight = 1, LeavingOutWeight = 5 });
        return options;
    }
}
