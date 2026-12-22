namespace VirtualEconomyIndex.Web.Components.Navigation;

/// <summary>
/// Tells a navigation provider, the footer or an error page whether a link target answers in this host, so that no link
/// is printed to a page that would answer 404 (owner report 2026-12-20: every header and footer link was dead in production).
/// </summary>
public interface INavigationTargetAvailability
{
    /// <summary>
    /// True when a content document is served at <paramref name="path"/>: a stored row whose file is published, or a draft
    /// while <c>Content:ShowDrafts</c> is on. False when there is none, when the lookup fails, and
    /// for a path not yet looked up while lookups are paused after a failure (<see cref="IsPausedAfterFailure"/>).
    /// </summary>
    ValueTask<bool> IsContentAvailableAsync(string path, CancellationToken cancellationToken);

    /// <summary>
    /// True for <see cref="NavigationOptions.FailurePauseSeconds"/> after a failed lookup. Links may then be hidden although their
    /// pages exist, so a caller must not remember a list built meanwhile for longer than that.
    /// </summary>
    bool IsPausedAfterFailure { get; }
}
