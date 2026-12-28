namespace VirtualEconomyIndex.Worker.Jobs.MoversJob;

/// <summary>What <c>MoversJob</c> saves between the steps of one run.</summary>
/// <param name="LastGame">The last game whose lists are done; the games are taken in the order of their identifiers.</param>
/// <param name="RowCount">Rows of the lists so far in this run.</param>
public sealed record MoversJobState(short LastGame, int RowCount);
