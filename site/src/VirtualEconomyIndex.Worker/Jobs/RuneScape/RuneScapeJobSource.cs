using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.RuneScape;

/// <summary>One <typeparamref name="TJob"/> per game of <see cref="RuneScapeGames"/>; the job takes the name of its game as an argument.</summary>
public sealed class RuneScapeJobSource<TJob>(IServiceProvider serviceProvider) : IBackgroundJobSource
    where TJob : IBackgroundJob
{
    public IEnumerable<IBackgroundJob> CreateJobs() =>
        [.. RuneScapeGames.Names.Select(gameName => (IBackgroundJob)ActivatorUtilities.CreateInstance<TJob>(serviceProvider, gameName))];
}
