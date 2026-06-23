using MediatR;

namespace MarketPal.Application.DataImport.Commands.ImportFilerSnapshots;

public record ImportFilerSnapshotsCommand(
    string Cik,
    int MaxQuarters = 8
) : IRequest<ImportFilerSnapshotsResult>;

public record ImportFilerSnapshotsResult(
    bool FilerFound,
    int QuartersImported,
    int HoldingsInserted,
    int HoldingsUpdated,
    int HoldingsMarkedSoldOut,
    int SectorsInserted,
    int SectorsUpdated,
    bool PerformanceSynced,
    long DurationMs);
