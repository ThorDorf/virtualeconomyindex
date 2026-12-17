using Microsoft.Extensions.Hosting;

namespace VirtualEconomyIndex.Worker.Tests.Scheduling.Running;

/// <summary>An <see cref="IHostApplicationLifetime"/> for tests without a host.</summary>
public sealed class StoppingApplicationLifetime : IHostApplicationLifetime, IDisposable
{
    private readonly CancellationTokenSource stopping = new();

    public CancellationToken ApplicationStarted => CancellationToken.None;

    public CancellationToken ApplicationStopping => stopping.Token;

    public CancellationToken ApplicationStopped => CancellationToken.None;

    public void StopApplication()
    {
        stopping.Cancel();
    }

    public void Dispose()
    {
        stopping.Dispose();
    }
}
