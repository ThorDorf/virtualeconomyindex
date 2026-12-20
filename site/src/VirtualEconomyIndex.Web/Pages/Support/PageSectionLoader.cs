namespace VirtualEconomyIndex.Web.Pages.Support;

/// <summary>
/// The section host of convention W11: resolves every <see cref="IPageSection{TContext}"/>, orders them by
/// <see cref="IPageSection{TContext}.Order"/> and then by full type name (ordinal), and awaits each in turn. A section
/// that returns <c>null</c> is omitted; a section that throws is logged and omitted, so one broken section never takes
/// the page down.
/// </summary>
public sealed partial class PageSectionLoader<TContext> : IPageSectionLoader<TContext>
{
    private readonly List<IPageSection<TContext>> sections;
    private readonly ILogger<PageSectionLoader<TContext>> logger;

    public PageSectionLoader(IEnumerable<IPageSection<TContext>> sections, ILogger<PageSectionLoader<TContext>> logger)
    {
        ArgumentNullException.ThrowIfNull(sections);
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        this.sections = sections
            .OrderBy(section => section.Order)
            .ThenBy(section => section.GetType().FullName, StringComparer.Ordinal)
            .ToList();
    }

    public async Task<IReadOnlyList<RenderedPageSection>> LoadAsync(TContext context, CancellationToken cancellationToken)
    {
        var rendered = new List<RenderedPageSection>(sections.Count);
        foreach (var section in sections)
        {
            cancellationToken.ThrowIfCancellationRequested();

            object? model;
            try
            {
                model = await section.BuildModelAsync(context, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
#pragma warning disable CA1031 // A failing section is dropped so the rest of the page still renders (task WEB-007 step 2).
            catch (Exception exception)
#pragma warning restore CA1031
            {
                LogSectionFailed(logger, exception, section.GetType().FullName, typeof(TContext).Name);
                continue;
            }

            if (model is not null)
            {
                rendered.Add(new RenderedPageSection(section.Order, section.PartialPath, model));
            }
        }

        return rendered;
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "The page section {SectionType} of {ContextType} failed and was left out of the page.")]
    private static partial void LogSectionFailed(ILogger logger, Exception exception, string? sectionType, string contextType);
}
