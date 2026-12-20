using System.Text.Json;

namespace VirtualEconomyIndex.Worker.Jobs.SitemapAssignmentJob;

/// <summary>The two parts of a run, in order.</summary>
public enum SitemapAssignmentPhase
{
    /// <summary>Names the <c>Indexable</c> pages that have none (step 2 of ING-042).</summary>
    AssignNames,

    /// <summary>Moves <c>content_changed_at_utc</c> of price pages whose daily value changed (step 3).</summary>
    MarkPriceChanges,
}

/// <summary>What <c>SitemapAssignmentJob</c> keeps in <c>job_state</c> between steps.</summary>
/// <param name="Phase">The part of the run to continue with.</param>
/// <param name="LastIdentifier">The last <c>page_index_states.identifier</c> of the previous batch of that part; 0 at its start.</param>
public sealed record SitemapAssignmentJobState(SitemapAssignmentPhase Phase, int LastIdentifier)
{
    public static SitemapAssignmentJobState Start { get; } = new(SitemapAssignmentPhase.AssignNames, 0);

    public static SitemapAssignmentJobState Parse(string? savedState)
    {
        if (string.IsNullOrWhiteSpace(savedState))
        {
            return Start;
        }

        try
        {
            var state = JsonSerializer.Deserialize<SitemapAssignmentJobState>(savedState);
            if (state is not null && Enum.IsDefined(state.Phase) && state.LastIdentifier >= 0)
            {
                return state;
            }
        }
        catch (JsonException)
        {
            // Unreadable state: start again; both parts are idempotent.
        }

        return Start;
    }

    public string Serialize() => JsonSerializer.Serialize(this);
}
