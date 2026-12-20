namespace VirtualEconomyIndex.Worker.Jobs.IndexDailyCloseJob;

/// <summary>A close, removal or rebalance of one index could not be done; the job logs it at <c>Critical</c> and fails the run.</summary>
public sealed class IndexDailyCloseException : Exception
{
    public IndexDailyCloseException()
    {
    }

    public IndexDailyCloseException(string message)
        : base(message)
    {
    }

    public IndexDailyCloseException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
