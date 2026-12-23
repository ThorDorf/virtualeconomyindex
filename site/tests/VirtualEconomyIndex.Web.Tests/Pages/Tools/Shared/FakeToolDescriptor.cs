using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Tests.Pages.Tools;

internal sealed class FakeToolDescriptor(string gameSlug, string toolSlug, int order = 0) : IToolDescriptor
{
    public string ToolSlug { get; } = toolSlug;

    public string GameSlug { get; } = gameSlug;

    public string TitleResourceKey => "Title";

    public string SummaryResourceKey => "Summary";

    public Type ResourceType => typeof(ToolShared);

    public int Order { get; } = order;

    public DateOnly LastModifiedOn => new(2026, 12, 19);
}
