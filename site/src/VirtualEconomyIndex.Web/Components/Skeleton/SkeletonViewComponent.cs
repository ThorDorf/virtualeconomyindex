using Microsoft.AspNetCore.Mvc;

namespace VirtualEconomyIndex.Web.Components.Skeleton;

/// <summary>
/// Placeholder blocks for a region that a script fills (design document section 4.10). The blocks are hidden from
/// assistive technology; the caller sets <c>aria-busy="true"</c> on its own container. Server-rendered primary content
/// never uses a skeleton.
/// </summary>
public sealed class SkeletonViewComponent : ViewComponent
{
    /// <summary>Builds the placeholder blocks.</summary>
    /// <param name="shape">The shape of each block. Required.</param>
    /// <param name="count">The number of blocks. Must be at least 1.</param>
    public IViewComponentResult Invoke(SkeletonShape shape, int count = 1)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);

        var model = new SkeletonViewModel(shape, count);

        return View("/Components/Skeleton/Default.cshtml", model);
    }
}
