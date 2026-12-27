using VirtualEconomyIndex.Worker.Jobs.ReferencePriceJobChanges;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ReferencePriceJobChanges;

/// <summary>A price chosen in a new way is never compared with one of the day before that was chosen in the old way.</summary>
public sealed class PriceMethodTests
{
    private static readonly DateTime Since = new(2026, 12, 23, 22, 50, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(5, false)]
    [InlineData(24, false)]
    [InlineData(25.9, false)]
    [InlineData(26, true)]
    [InlineData(100, true)]
    public void ADayIsComparedOnceBothEndsHaveTheMethod(double hoursSince, bool isCompared)
    {
        Assert.Equal(isCompared, ReferencePriceChangeStep.IsSameMethodForDay(Since.AddHours(hoursSince), Since, TimeSpan.FromHours(2)));
    }
}
