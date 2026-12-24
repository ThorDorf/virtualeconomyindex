using Microsoft.Extensions.Localization;

namespace VirtualEconomyIndex.Web.Pages.Play;

/// <summary>How far a round is: one mark for each question, right, wrong or still open.</summary>
/// <param name="Outcomes">For every answer so far whether it was right.</param>
/// <param name="QuestionCount">The number of questions of the round.</param>
/// <param name="Text">The texts of the game, with the names of the marks.</param>
public sealed record GameMarks(IReadOnlyList<bool> Outcomes, int QuestionCount, IStringLocalizer Text);
