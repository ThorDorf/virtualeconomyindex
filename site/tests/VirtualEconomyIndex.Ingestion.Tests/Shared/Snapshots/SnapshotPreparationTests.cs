using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Tests.Shared.Snapshots;

public sealed class SnapshotPreparationTests
{
    [Fact]
    public void A_cursor_of_five_hundred_characters_and_zero_units_are_accepted()
    {
        var cursor = new string('c', SnapshotPreparation.MaximumResumeCursorLength);

        var preparation = new SnapshotPreparation(SnapshotPreparationStatus.InProgress, cursor, 0, null, "starting");

        Assert.Equal(500, SnapshotPreparation.MaximumResumeCursorLength);
        Assert.Equal(cursor, preparation.ResumeCursor);
        Assert.Equal(0, preparation.CompletedUnits);
        Assert.Null(preparation.TotalUnits);
    }

    [Fact]
    public void A_null_cursor_is_accepted()
    {
        var preparation = new SnapshotPreparation(SnapshotPreparationStatus.Ready, null, 10, 10, "ready");

        Assert.Null(preparation.ResumeCursor);
        Assert.Equal(SnapshotPreparationStatus.Ready, preparation.Status);
    }

    [Fact]
    public void A_cursor_longer_than_five_hundred_characters_throws()
    {
        var cursor = new string('c', SnapshotPreparation.MaximumResumeCursorLength + 1);

        Assert.Throws<ArgumentException>(() => new SnapshotPreparation(SnapshotPreparationStatus.InProgress, cursor, 0, null, "starting"));
    }

    [Fact]
    public void Negative_completed_units_throw()
    {
        Assert.Throws<ArgumentException>(() => new SnapshotPreparation(SnapshotPreparationStatus.InProgress, null, -1, 10, "starting"));
    }

    [Fact]
    public void A_with_expression_is_validated_too()
    {
        var preparation = new SnapshotPreparation(SnapshotPreparationStatus.InProgress, "cursor", 1, 10, "starting");

        Assert.Throws<ArgumentException>(() => preparation with { ResumeCursor = new string('c', 501) });
        Assert.Throws<ArgumentException>(() => preparation with { CompletedUnits = -5 });
        Assert.Equal("next", (preparation with { ResumeCursor = "next" }).ResumeCursor);
    }
}
