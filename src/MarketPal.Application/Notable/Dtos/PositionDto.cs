namespace MarketPal.Application.Notable.Dtos;

// Shared between notable-investor 13F positions and (future) user-managed portfolio positions.
// 13F-specific fields (ChangeQoQPct, IsNew, IsSoldOut, FirstAddedQuarter) are nullable so
// user-portfolio responses can leave them null without changing the contract.
public record PositionDto(
    Guid? StockId,
    string? Symbol,
    string NameOfIssuer,
    long Shares,
    long ValueUsd,
    decimal WeightPct,
    decimal? ChangeQoQPct,
    bool? IsNew,
    bool? IsSoldOut,
    string? FirstAddedQuarter
);
