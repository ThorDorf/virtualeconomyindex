using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Domain.Tests.Catalogue;

public sealed class RuneScapeExperienceTests
{
    [Fact]
    public void Levels_start_at_the_experience_the_game_shows()
    {
        Assert.Equal([0, 83, 737_627, 13_034_431], new[] { 1, 2, 70, 99 }.Select(RuneScapeExperience.ForLevel));
    }
}
