namespace VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Writing;

/// <summary>
/// The counts of one written poll: observations received, observations written because price or quantity changed,
/// observations rejected by the ingestion outlier rule (PROD-4), observations dropped because no exchange rate exists for
/// their currency, listed variants marked as delisted, and prices withheld because the source needs a reference price and the
/// variant has none.
/// </summary>
public sealed record PollWriteResult(int Seen, int Changed, int Rejected, int Unconvertible, int Delisted, int Withheld = 0);
