namespace VirtualEconomyIndex.Worker.Jobs.RuneScape;

/// <summary>The games the RuneScape wiki publishes prices of. The name starts the job names of the game and ends its configuration sections.</summary>
internal static class RuneScapeGames
{
    public static IReadOnlyList<string> Names { get; } = ["OldSchoolRuneScape", "RuneScape3"];
}
