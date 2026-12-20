using VirtualEconomyIndex.Web.Components.Sparkline;

namespace VirtualEconomyIndex.Web.Tests.Components.Sparkline;

/// <summary>Arguments of the sparkline view component; the markup is covered by <see cref="SparklineMarkupTests"/>.</summary>
public sealed class SparklineViewComponentTests
{
    [Fact]
    public void Null_points_are_rejected()
    {
        var component = new SparklineViewComponent();

        Assert.Throws<ArgumentNullException>(() => component.Invoke(null!));
    }
}
