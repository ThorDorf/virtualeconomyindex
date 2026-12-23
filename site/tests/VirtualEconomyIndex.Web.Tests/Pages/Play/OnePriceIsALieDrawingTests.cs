using VirtualEconomyIndex.Web.Pages.Play.OnePriceIsALie;

namespace VirtualEconomyIndex.Web.Tests.Pages.Play;

public sealed class OnePriceIsALieDrawingTests
{
    private static readonly string[] Games = ["cs2", "rust", "tf2", "osrs"];

    /// <summary>The page calls every price but one real: exactly one may differ, and by as much as is configured.</summary>
    [Fact]
    public void EveryQuestionShowsRealPricesAndOneClearLie()
    {
        var candidates = Games
            .SelectMany((game, number) => Enumerable.Range(1, 40).Select(index => new OnePriceIsALieCandidate((number * 1000) + index, game, index * index)))
            .ToList();

        var rounds = OnePriceIsALieDrawing.Draw(candidates, 2026122401, 3, 10, 4, 9m, 3m, 3);

        Assert.Equal(3, rounds.Count);
        var asked = rounds.SelectMany(round => round).SelectMany(question => question).Select(draw => draw.Candidate.VariantIdentifier).ToList();
        Assert.Equal(asked.Count, asked.Distinct().Count());
        foreach (var question in rounds.SelectMany(round => round))
        {
            Assert.Equal(4, question.Select(draw => draw.Candidate.Group).Distinct().Count());
            var lie = Assert.Single(question, draw => draw.ShownPrice != draw.Candidate.Price);
            var factor = Math.Max(lie.ShownPrice, lie.Candidate.Price) / Math.Min(lie.ShownPrice, lie.Candidate.Price);
            Assert.InRange(factor, 2.6m, 10m);
        }
    }
}
