using VirtualEconomyIndex.Data.Queries.Pricing;

namespace VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;

/// <summary>
/// Where a visitor stands in a round, worked out from the answers so far. It holds the price of the next item only as
/// <see cref="Items"/>; the page prints an item's price only up to position <see cref="AnswerCount"/>.
/// </summary>
public sealed class HigherOrLowerProgress
{
    /// <summary>The answer "the next item costs more".</summary>
    public const char HigherAnswer = 'h';

    /// <summary>The answer "the next item costs less".</summary>
    public const char LowerAnswer = 'l';

    private HigherOrLowerProgress(IReadOnlyList<HigherOrLowerItemReadModel> items, string answers, IReadOnlyList<bool> outcomes, bool endsAtFirstMistake)
    {
        Items = items;
        Answers = answers;
        Outcomes = outcomes;
        IsFinished = answers.Length == items.Count - 1 || (endsAtFirstMistake && outcomes.Contains(false));
    }

    /// <summary>The items of the round, one more than there are questions.</summary>
    public IReadOnlyList<HigherOrLowerItemReadModel> Items { get; }

    /// <summary>The answers so far, one letter each.</summary>
    public string Answers { get; }

    /// <summary>Whether each answer was right, in the order of the questions.</summary>
    public IReadOnlyList<bool> Outcomes { get; }

    /// <summary>True when no question is left.</summary>
    public bool IsFinished { get; }

    public int AnswerCount => Outcomes.Count;

    public int QuestionCount => Items.Count - 1;

    public int CorrectCount => Outcomes.Count(outcome => outcome);

    /// <summary>The number of right answers in a row up to now.</summary>
    public int Streak => Outcomes.Reverse().TakeWhile(outcome => outcome).Count();

    /// <summary>The last item whose price is known: the first item, or the item of the last answer.</summary>
    public HigherOrLowerItemReadModel KnownItem => Items[AnswerCount];

    /// <summary>The item before <see cref="KnownItem"/>, or null before the first answer.</summary>
    public HigherOrLowerItemReadModel? PreviousItem => AnswerCount == 0 ? null : Items[AnswerCount - 1];

    /// <summary>The item whose price is asked for, or null when the round is finished.</summary>
    public HigherOrLowerItemReadModel? HiddenItem => IsFinished ? null : Items[AnswerCount + 1];

    /// <summary>
    /// Checks the answers against the items. Null when they do not belong to the round: another letter, more answers than
    /// questions, or answers after the mistake that ended a free game.
    /// </summary>
    public static HigherOrLowerProgress? Create(IReadOnlyList<HigherOrLowerItemReadModel> items, string answers, bool endsAtFirstMistake)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(answers);

        if (items.Count < 2 || answers.Length > items.Count - 1)
        {
            return null;
        }

        var outcomes = new List<bool>(answers.Length);
        for (var position = 0; position < answers.Length; position++)
        {
            if (answers[position] is not (HigherAnswer or LowerAnswer) || (endsAtFirstMistake && outcomes.Contains(false)))
            {
                return null;
            }

            var isHigher = items[position + 1].ClosePrice > items[position].ClosePrice;
            outcomes.Add(isHigher == (answers[position] == HigherAnswer));
        }

        return new HigherOrLowerProgress(items, answers, outcomes, endsAtFirstMistake);
    }
}
