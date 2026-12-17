using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Tests.Scheduling.Contracts;

public sealed class JobStepResultTests
{
    [Fact]
    public void Completed_finishes_the_run_without_saved_state()
    {
        var result = JobStepResult.Completed(12, 2, "done");

        Assert.True(result.IsComplete);
        Assert.Null(result.SavedState);
        Assert.Equal(12, result.ProcessedCount);
        Assert.Equal(2, result.FailedCount);
        Assert.Null(result.RemainingCount);
        Assert.Equal("done", result.Summary);
    }

    [Fact]
    public void Continue_keeps_the_saved_state_and_the_remaining_count()
    {
        var result = JobStepResult.Continue("{\"lastKey\":42}", 1000, 0, 5000, "batch");

        Assert.False(result.IsComplete);
        Assert.Equal("{\"lastKey\":42}", result.SavedState);
        Assert.Equal(1000, result.ProcessedCount);
        Assert.Equal(0, result.FailedCount);
        Assert.Equal(5000, result.RemainingCount);
        Assert.Equal("batch", result.Summary);
    }

    [Fact]
    public void Saved_state_of_exactly_the_maximum_length_is_accepted()
    {
        var savedState = new string('x', JobStepResult.MaximumSavedStateLength);

        var result = JobStepResult.Continue(savedState, 0, 0, null, "long");

        Assert.Equal(4000, result.SavedState!.Length);
    }

    [Fact]
    public void Saved_state_longer_than_4000_characters_is_rejected()
    {
        var savedState = new string('x', 4001);

        Assert.Throws<ArgumentException>(() => JobStepResult.Continue(savedState, 0, 0, null, "too long"));
        Assert.Throws<ArgumentException>(() => new JobStepResult(true, savedState, 0, 0, null, "too long"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Continue_without_saved_state_is_rejected(string? savedState)
    {
        Assert.Throws<ArgumentException>(() => JobStepResult.Continue(savedState!, 0, 0, null, "no state"));
        Assert.Throws<ArgumentException>(() => new JobStepResult(false, savedState, 0, 0, null, "no state"));
    }
}
