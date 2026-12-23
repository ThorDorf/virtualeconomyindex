using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Pages.Tools.CaseExpectedValue;

/// <summary>What the case the tool opens with returns on average.</summary>
internal sealed class CaseExpectedValueHighlight(
    IContainerListQuery containerListQuery,
    IDisplayFormatter formatter,
    IStringLocalizer<CaseExpectedValueModel> text) : IToolHighlight
{
    public string ToolSlug => CaseExpectedValueModel.Slug;

    public async Task<ToolHighlight?> GetAsync(string gameSlug, CancellationToken cancellationToken)
    {
        var list = await containerListQuery.GetAsync(
            gameSlug, ContainerListSort.ReleasedOnDescending, new PagedRequest(1, CaseExpectedValueModel.MaximumContainers), cancellationToken);
        var newest = list?.Containers.FirstOrDefault(container => container.ContainerType == ContainerType.Case && container.ExpectedValue is not null);
        return newest?.ReturnRatio is { } ratio
            ? new ToolHighlight(text["CardAnswer", newest.ItemName].Value, formatter.FormatSharePercent(ratio * 100m)) { ImageKey = newest.ImageSourceUrl }
            : null;
    }
}
