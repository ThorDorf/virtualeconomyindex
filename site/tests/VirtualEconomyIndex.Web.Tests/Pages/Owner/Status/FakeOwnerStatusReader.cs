using VirtualEconomyIndex.Web.Features.Analytics;
using VirtualEconomyIndex.Web.Pages.Owner.Status;

namespace VirtualEconomyIndex.Web.Tests.Pages.Owner.Status;

/// <summary>A reader that returns one fixed report and counts its calls.</summary>
internal sealed class FakeOwnerStatusReader(OwnerStatusReport report) : IOwnerStatusReader
{
    public int CallCount { get; private set; }

    public Task<OwnerStatusReport> ReadAsync(CancellationToken cancellationToken)
    {
        CallCount++;
        return Task.FromResult(report);
    }

    /// <summary>A report with one row in every section, read at <paramref name="readAtUtc"/>.</summary>
    public static OwnerStatusReport CreateReport(DateTime readAtUtc) => new(
        readAtUtc,
        new JobRunCallStatus(readAtUtc.AddMinutes(-1), readAtUtc.AddMinutes(-1).AddSeconds(12), "budget milliseconds=12000 of=45000 still-due=0"),
        [
            new JobStatusRow("FakeFailingJob", readAtUtc.AddMinutes(-2), readAtUtc.AddMinutes(-2).AddSeconds(3), "Failed", 0, 1, "fake summary", null, false, null, null, 3),
        ],
        [
            new ConnectorStatusRow("FakeConnector", readAtUtc, readAtUtc, 200, 0, null, 10, 9, 4, 0, "Closed"),
        ],
        [new FreshShareRow("Fake Marketplace", 10, 9)],
        [new LogRow(readAtUtc.AddMinutes(-3), "Error", "Fake.Category", "fake log message", "fake exception text")],
        [new LogRow(readAtUtc.AddMinutes(-4), "Failed", "FakeFailingJob", "fake job error", null)],
        [new PageViewRow(DateOnly.FromDateTime(readAtUtc), 7)],
        [new VisitPageTypeRow(VisitPageType.Item, 4, 8, 2)],
        [new OutboundClickRow("Fake Marketplace", 12, 3)],
        [new DataKeyRow("Fake bot", readAtUtc.AddDays(-3), DateOnly.FromDateTime(readAtUtc), 40, 2, 0)],
        5,
        1,
        [new TableSizeRow("fake_table", 5, 16384, 16384)],
        new DatabaseFacts("8.4.0-fake", true, 151, 100, 1.5),
        new ProcessFacts(readAtUtc.AddHours(-1), 100L * 1024 * 1024));
}
