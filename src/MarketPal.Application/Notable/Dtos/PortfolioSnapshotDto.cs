namespace MarketPal.Application.Notable.Dtos;

// `Sectors` is always returned in full (FMP's industry taxonomy caps it at ~40 entries).
public record PortfolioSnapshotDto(
    int Year,
    int Quarter,
    int TotalPositions,
    List<PositionDto> Positions,
    List<SectorDto> Sectors
);
