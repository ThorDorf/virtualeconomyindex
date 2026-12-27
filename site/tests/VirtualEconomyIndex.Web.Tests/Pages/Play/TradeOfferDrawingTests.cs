using VirtualEconomyIndex.Web.Pages.Play.TradeOffer;

namespace VirtualEconomyIndex.Web.Tests.Pages.Play;

public sealed class TradeOfferDrawingTests
{
    /// <summary>The page says what an offer wins or loses: one side must be clearly worth more, and neither answer may be a safe bet.</summary>
    [Fact]
    public void EveryOfferHasOneSideThatIsClearlyWorthMore()
    {
        var candidates = Enumerable.Range(1, 300).Select(index => new TradeOfferCandidate(index, 3m + (index * index * 0.01m))).ToList();

        var rounds = TradeOfferDrawing.Draw(candidates, 2026122401, new TradeOfferOptions());

        Assert.Equal(3, rounds.Count);
        var offered = rounds.SelectMany(round => round).SelectMany(offer => offer.Given.Concat(offer.Received)).Select(item => item.VariantIdentifier).ToList();
        Assert.Equal(offered.Count, offered.Distinct().Count());
        foreach (var round in rounds)
        {
            Assert.InRange(round.Count(offer => offer.Received.Sum(item => item.Price) > offer.Given.Sum(item => item.Price)), 4, 6);
            foreach (var offer in round)
            {
                var given = offer.Given.Sum(item => item.Price);
                var received = offer.Received.Sum(item => item.Price);
                Assert.InRange(Math.Max(given, received) / Math.Min(given, received), 1.13m, 2.02m);
            }
        }
    }
}
