namespace VirtualEconomyIndex.Web.Pages.Support;

/// <summary>
/// One section of a page that a shell task hosts and another task adds (convention W11 of <c>docs/tasks/WEB-pages.md</c>).
/// A section task implements it for the shell's context record and registers the class from its own module.
/// </summary>
/// <typeparam name="TContext">The context record the shell page defines.</typeparam>
public interface IPageSection<TContext>
{
    /// <summary>The position on the page: the specification's section number times 100.</summary>
    int Order { get; }

    /// <summary>The application-relative path of the partial that renders the model, for example <c>~/Pages/Items/History/_PriceHistory.cshtml</c>.</summary>
    string PartialPath { get; }

    /// <summary>Builds the partial's model, or returns <c>null</c> to omit the section.</summary>
    ValueTask<object?> BuildModelAsync(TContext context, CancellationToken cancellationToken);
}
