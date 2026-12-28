namespace VirtualEconomyIndex.Web.Pages.Play;

/// <summary>The end of a round in up to three stars: half of the answers right, seven in ten, nine in ten.</summary>
public sealed record GameStars(int CorrectCount, int QuestionCount)
{
    /// <summary>How many tenths of the answers each star asks for.</summary>
    private static readonly int[] TenthsPerStar = [5, 7, 9];

    /// <summary>For each star whether it is won.</summary>
    public IEnumerable<bool> Won => TenthsPerStar.Select(tenths => CorrectCount * 10 >= QuestionCount * tenths);
}
