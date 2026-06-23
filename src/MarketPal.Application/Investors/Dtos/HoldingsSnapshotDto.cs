namespace MarketPal.Application.Investors.Dtos;

public record HoldingsSnapshotDto(
    int Year,
    int Quarter,
    int TotalPositions,
    decimal TotalSnapshotValueUsd,
    decimal? TotalCurrentValueUsd,
    IReadOnlyList<FilerHoldingDto> Positions,
    IReadOnlyList<FilerSectorDto> Sectors,
    int Page,
    int PageSize,
    int TotalPages);
