namespace VirtualEconomyIndex.Web.Seo.LaunchChecklist;

/// <summary>One line, or part of a line, of the launch checklist (search playbook section 11.1) that a program can check.</summary>
public interface ILaunchCheck
{
    string Name { get; }

    /// <param name="client">A client that does not follow redirects and keeps no cookies.</param>
    /// <param name="origin">The running origin to check, for example <c>https://virtualeconomyindex.com/</c>.</param>
    /// <param name="cancellationToken">Cancels the check.</param>
    Task<LaunchCheckResult> RunAsync(HttpClient client, Uri origin, CancellationToken cancellationToken);
}
