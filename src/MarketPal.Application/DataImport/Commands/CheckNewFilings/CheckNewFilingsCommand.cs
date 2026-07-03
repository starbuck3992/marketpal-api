using MediatR;

namespace MarketPal.Application.DataImport.Commands.CheckNewFilings;

/// <summary>
/// Scans FMP's latest-13F-filings feed for filings by tracked (featured) filers,
/// records them in investors.filings and — for new filings and amendments —
/// triggers the per-filer 13F resync so the data is fresh before anyone looks.
/// Cheap on quota: pages the feed (newest first) until entries get older than
/// <paramref name="LookbackDays"/>, capped at <paramref name="MaxPages"/> calls.
/// </summary>
public record CheckNewFilingsCommand(
    int LookbackDays = 7,
    int MaxPages = 20,
    bool TriggerSync = true) : IRequest<CheckNewFilingsResult>;

public record CheckNewFilingsResult(
    int ScannedRows,
    int NewFilings,
    int UpdatedFilings,
    List<string> SyncedCiks,
    List<string> FailedSyncCiks);
