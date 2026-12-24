using System.Text.Json;
using System.Text.Json.Serialization;

namespace VirtualEconomyIndex.Worker.Jobs.LinkGraphJob;

/// <summary>The parts of one run, in order.</summary>
internal enum LinkGraphPhase
{
    /// <summary>Removes leftovers of a lost run and counts the crawl set.</summary>
    Start,

    /// <summary>Crawls the <c>Indexable</c> and <c>NoIndex</c> rows of <c>page_index_states</c>.</summary>
    Pages,

    /// <summary>Crawls the sitemap URLs (and the home page) that the first part did not cover.</summary>
    SitemapPages,

    /// <summary>Requests each link target once that is neither a known page nor a redirect.</summary>
    Targets,

    /// <summary>Gives every page its measures and writes the report, in one transaction.</summary>
    Publish,

    /// <summary>Copies the links found to <c>internal_links</c>, a batch of pages per transaction.</summary>
    Links,

    /// <summary>Removes the links found. A step of its own: a repeated <see cref="Links"/> step needs them again.</summary>
    Cleanup,
}

/// <summary>What <see cref="LinkGraphJob"/> keeps in <c>job_state</c> between steps.</summary>
internal sealed class LinkGraphJobState
{
    /// <summary>
    /// <c>internal_link_candidates.job_run_identifier</c> of the run: the <c>job_runs</c> row of its first step. The identifier the
    /// runner passes changes with every step.
    /// </summary>
    public long RunIdentifier { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter<LinkGraphPhase>))]
    public LinkGraphPhase Phase { get; set; }

    /// <summary>The last crawled row of <see cref="LinkGraphPhase.Pages"/>, or the last copied one of <see cref="LinkGraphPhase.Links"/>.</summary>
    public int LastPageIdentifier { get; set; }

    /// <summary>The last finished path of <see cref="LinkGraphPhase.SitemapPages"/> or <see cref="LinkGraphPhase.Targets"/>.</summary>
    public string LastPath { get; set; } = string.Empty;

    /// <summary>Pages without a <c>page_index_states</c> row given a negative source identifier so far.</summary>
    public int PagesWithoutRowCount { get; set; }

    public int CrawlSetSize { get; set; }

    public int CrawledPageCount { get; set; }

    public int FailedRequestCount { get; set; }

    /// <summary>The counts of the report, for the summary of the completed run. Set by <see cref="LinkGraphPhase.Publish"/>.</summary>
    public string? ReportSummary { get; set; }

    /// <summary>Null when there is no saved state or it cannot be read; the job then starts a new run.</summary>
    public static LinkGraphJobState? Parse(string? savedState)
    {
        if (string.IsNullOrWhiteSpace(savedState))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<LinkGraphJobState>(savedState);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public string Serialize() => JsonSerializer.Serialize(this);
}
