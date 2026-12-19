namespace VirtualEconomyIndex.Web.Pages.Support;

/// <summary>Builds the models of every <see cref="IPageSection{TContext}"/> registered for one context type.</summary>
/// <typeparam name="TContext">The context record the shell page defines.</typeparam>
public interface IPageSectionLoader<TContext>
{
    /// <summary>
    /// Returns the sections in <see cref="IPageSection{TContext}.Order"/>, then type name, order; a section whose model is
    /// <c>null</c> or whose builder throws is left out.
    /// </summary>
    Task<IReadOnlyList<RenderedPageSection>> LoadAsync(TContext context, CancellationToken cancellationToken);
}
