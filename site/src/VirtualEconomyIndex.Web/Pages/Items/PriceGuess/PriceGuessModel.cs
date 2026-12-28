using VirtualEconomyIndex.Web.Pages.Play.TomorrowPrice;

namespace VirtualEconomyIndex.Web.Pages.Items.PriceGuess;

/// <summary>The model of <c>_PriceGuess.cshtml</c>.</summary>
/// <param name="Question">The item with its last closing price.</param>
/// <param name="Day">The day of the guess.</param>
/// <param name="AnswerAtUtc">When the next closing price, the answer, is there.</param>
public sealed record PriceGuessModel(TomorrowPriceQuestion Question, DateOnly Day, DateTime AnswerAtUtc);
