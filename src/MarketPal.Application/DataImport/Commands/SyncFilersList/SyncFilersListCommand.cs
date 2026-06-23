using MediatR;

namespace MarketPal.Application.DataImport.Commands.SyncFilersList;

public record SyncFilersListCommand : IRequest<SyncFilersListResult>;

public record SyncFilersListResult(
    int Inserted,
    int Updated,
    int Total,
    long DurationMs);
