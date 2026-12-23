namespace VirtualEconomyIndex.Web.Pages.Play.TomorrowPrice;

/// <summary>What became of the price after the guess.</summary>
/// <param name="Question">The question as it was asked.</param>
/// <param name="SaidMore">What the visitor said.</param>
/// <param name="NextPriceText">The next closing price as printed.</param>
/// <param name="IsRight">Null when both prices read the same: nobody was wrong.</param>
public sealed record TomorrowPriceAnswer(TomorrowPriceQuestion Question, bool SaidMore, string NextPriceText, bool? IsRight)
{
    /// <summary>The value <c>daily-game.js</c> keeps: right, wrong or same.</summary>
    public string Outcome => IsRight switch { true => "right", false => "wrong", null => "same" };
}
