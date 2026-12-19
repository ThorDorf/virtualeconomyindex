using System.Text.Json;

namespace VirtualEconomyIndex.Worker.Jobs.SearchDocumentRefreshJob;

/// <summary>What <c>SearchDocumentRefreshJob</c> keeps in <c>job_state</c> between steps: the index of the next document type to refresh.</summary>
/// <param name="NextIndex">The position in the document type list of the next type to refresh.</param>
internal sealed record SearchDocumentRefreshJobState(int NextIndex)
{
    public static SearchDocumentRefreshJobState Parse(string? savedState, int documentTypeCount)
    {
        if (string.IsNullOrWhiteSpace(savedState))
        {
            return new SearchDocumentRefreshJobState(0);
        }

        try
        {
            var state = JsonSerializer.Deserialize<SearchDocumentRefreshJobState>(savedState);
            if (state is not null && state.NextIndex >= 0 && state.NextIndex < documentTypeCount)
            {
                return state;
            }
        }
        catch (JsonException)
        {
            // Unreadable state: start again; every refresh is idempotent.
        }

        return new SearchDocumentRefreshJobState(0);
    }

    public string Serialize()
    {
        return JsonSerializer.Serialize(this);
    }
}
