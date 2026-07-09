using Gridify;
using MarketPal.Application.Investors.Dtos;
using MediatR;

namespace MarketPal.Application.Investors.Queries.GetInvestors;

public record GetInvestorsQuery(
    bool Featured,
    GridifyQuery Grid,
    // Slim skips the holdings-derived enrichment (top positions + QoQ/YoY value changes),
    // the two expensive queries. For callers that only need the scalar fields already on
    // the filer/performance rows (e.g. the FE track-record scatter). Those enriched fields
    // come back null/empty when slim.
    bool Slim = false,
    // Tracked → ALL active filers with performance data (the featured 10 + previously-featured
    // ones whose data is still in the DB), not just the starred list. Overrides Featured.
    bool Tracked = false
) : IRequest<GetInvestorsResult>;

public record GetInvestorsResult(
    bool ValidGridQuery,
    string? GridError,
    PagedListDto<InvestorListItemDto>? List);
