using MediatR;

namespace MarketPal.Application.DataImport.Commands.CheckNewFilings;

/// <summary>
/// Scans FMP's latest-13F-filings feed for filings by tracked (featured) filers,
/// records them in investors.filings and — for new filings and amendments —
/// triggers the per-filer 13F resync so the data is fresh before anyone looks.
/// Cheap on quota: pages the feed (newest first) and stops as soon as entries get
/// older than <paramref name="LookbackDays"/> — so it always covers the full window
/// regardless of volume. <paramref name="MaxPages"/> is a runaway backstop only (set
/// well above a peak-season window); if it's ever hit before the cutoff the handler
/// logs a TRUNCATION warning so a missed filing is never silent.
/// </summary>
public record CheckNewFilingsCommand(
    int LookbackDays = 7,
    int MaxPages = 1000,
    bool TriggerSync = true) : IRequest<CheckNewFilingsResult>;

public record CheckNewFilingsResult(
    int ScannedRows,
    int NewFilings,
    int UpdatedFilings,
    List<string> SyncedCiks,
    List<string> FailedSyncCiks);
