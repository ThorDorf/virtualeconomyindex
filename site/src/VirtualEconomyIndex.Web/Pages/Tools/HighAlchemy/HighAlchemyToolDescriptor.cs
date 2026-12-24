using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Pages.Tools.HighAlchemy;

/// <summary>The tool in one of the games that have rules for the spell.</summary>
public sealed class HighAlchemyToolDescriptor(string gameSlug) : IToolDescriptor
{
    public string ToolSlug => HighAlchemyModel.Slug;

    public string GameSlug => gameSlug;

    public string TitleResourceKey => "Heading";

    public string SummaryResourceKey => "Purpose";

    public Type ResourceType => typeof(HighAlchemyModel);

    public int Order => 4;

    public DateOnly LastModifiedOn { get; } = new(2026, 12, 23);

    public int? Tint => 5;
}
