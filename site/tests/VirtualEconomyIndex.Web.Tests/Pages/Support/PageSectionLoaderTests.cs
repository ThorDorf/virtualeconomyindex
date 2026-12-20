using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Tests.Pages.Support;

public sealed class PageSectionLoaderTests
{
    private static readonly LoaderContext Context = new("context value");

    [Fact]
    public async Task Sections_come_back_in_order_whatever_their_registration_order()
    {
        var loader = CreateLoader(new FakeSection(500, "late"), new FakeSection(100, "early"), new FakeSection(300, "middle"));

        var sections = await loader.LoadAsync(Context, CancellationToken.None);

        Assert.Equal([100, 300, 500], sections.Select(section => section.Order));
        Assert.Equal(["early:context value", "middle:context value", "late:context value"], sections.Select(section => section.Model));
        Assert.All(sections, section => Assert.Equal(FakeSection.Partial, section.PartialPath));
    }

    [Fact]
    public async Task Sections_with_the_same_order_are_ordered_by_type_name()
    {
        var loader = CreateLoader(new ZuluSection(), new AlphaSection());

        var sections = await loader.LoadAsync(Context, CancellationToken.None);

        Assert.Equal(["alpha", "zulu"], sections.Select(section => section.Model));
    }

    [Fact]
    public async Task A_section_whose_model_is_null_is_left_out()
    {
        var loader = CreateLoader(new FakeSection(100, "kept"), new FakeSection(200, model: null));

        var sections = await loader.LoadAsync(Context, CancellationToken.None);

        var section = Assert.Single(sections);
        Assert.Equal(100, section.Order);
    }

    [Fact]
    public async Task A_throwing_section_is_logged_and_left_out_and_the_others_still_load()
    {
        var logger = new RecordingLogger<PageSectionLoader<LoaderContext>>();
        var loader = new PageSectionLoader<LoaderContext>(
            [new FakeSection(100, "before"), new ThrowingSection(200), new FakeSection(300, "after")],
            logger);

        var sections = await loader.LoadAsync(Context, CancellationToken.None);

        Assert.Equal([100, 300], sections.Select(section => section.Order));
        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.IsType<InvalidOperationException>(entry.Exception);
        Assert.Contains(typeof(ThrowingSection).FullName!, entry.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Cancellation_is_not_swallowed()
    {
        using var cancellation = new CancellationTokenSource();
        var loader = CreateLoader(new CancellingSection(cancellation), new FakeSection(200, "never"));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => loader.LoadAsync(Context, cancellation.Token));
    }

    [Fact]
    public async Task No_section_gives_an_empty_list()
    {
        var loader = CreateLoader();

        Assert.Empty(await loader.LoadAsync(Context, CancellationToken.None));
    }

    private static PageSectionLoader<LoaderContext> CreateLoader(params IPageSection<LoaderContext>[] sections) =>
        new(sections, NullLogger<PageSectionLoader<LoaderContext>>.Instance);

    public sealed record LoaderContext(string Value);

    private sealed class FakeSection(int order, string? model) : IPageSection<LoaderContext>
    {
        public const string Partial = "~/Pages/Testing/_Fake.cshtml";

        public int Order => order;

        public string PartialPath => Partial;

        public ValueTask<object?> BuildModelAsync(LoaderContext context, CancellationToken cancellationToken) =>
            ValueTask.FromResult<object?>(model is null ? null : model + ":" + context.Value);
    }

    private sealed class AlphaSection : IPageSection<LoaderContext>
    {
        public int Order => 100;

        public string PartialPath => "~/Pages/Testing/_Alpha.cshtml";

        public ValueTask<object?> BuildModelAsync(LoaderContext context, CancellationToken cancellationToken) =>
            ValueTask.FromResult<object?>("alpha");
    }

    private sealed class ZuluSection : IPageSection<LoaderContext>
    {
        public int Order => 100;

        public string PartialPath => "~/Pages/Testing/_Zulu.cshtml";

        public ValueTask<object?> BuildModelAsync(LoaderContext context, CancellationToken cancellationToken) =>
            ValueTask.FromResult<object?>("zulu");
    }

    private sealed class ThrowingSection(int order) : IPageSection<LoaderContext>
    {
        public int Order => order;

        public string PartialPath => "~/Pages/Testing/_Throwing.cshtml";

        public async ValueTask<object?> BuildModelAsync(LoaderContext context, CancellationToken cancellationToken)
        {
            await Task.Yield();
            throw new InvalidOperationException("The section failed.");
        }
    }

    private sealed class CancellingSection(CancellationTokenSource cancellation) : IPageSection<LoaderContext>
    {
        public int Order => 100;

        public string PartialPath => "~/Pages/Testing/_Cancelling.cshtml";

        public async ValueTask<object?> BuildModelAsync(LoaderContext context, CancellationToken cancellationToken)
        {
            await cancellation.CancelAsync();
            cancellationToken.ThrowIfCancellationRequested();
            return "unreachable";
        }
    }
}
