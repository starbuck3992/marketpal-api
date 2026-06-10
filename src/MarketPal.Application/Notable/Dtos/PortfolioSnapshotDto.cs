namespace MarketPal.Application.Notable.Dtos;

public record PortfolioSnapshotDto(
    int Year,
    int Quarter,
    List<PositionDto> Positions,
    List<SectorDto> Sectors
);
