using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Domain.Tests.Catalogue;

public sealed class RuneScapeExperienceTests
{
    [Fact]
    public void Levels_start_at_the_experience_the_game_shows()
    {
        Assert.Equal(83, RuneScapeExperience.ForLevel(2));
        Assert.Equal(737_627, RuneScapeExperience.ForLevel(70));
        Assert.Equal(13_034_431, RuneScapeExperience.ForLevel(99));
    }
}
