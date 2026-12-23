using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Data.Queries.Pricing;

namespace VirtualEconomyIndex.Web.Features.Accounts.Newsletter;

/// <param name="Lead">The move that the subject and the top of the email are about.</param>
/// <param name="Up">Further rises, the most interesting first.</param>
/// <param name="Down">Falls, the most interesting first.</param>
/// <param name="Indexes">The indexes with a change over the week.</param>
public sealed record WeeklyEmailContent(
    WeeklyMoveReadModel Lead,
    IReadOnlyList<WeeklyMoveReadModel> Up,
    IReadOnlyList<WeeklyMoveReadModel> Down,
    IReadOnlyList<IndexListEntryReadModel> Indexes);
