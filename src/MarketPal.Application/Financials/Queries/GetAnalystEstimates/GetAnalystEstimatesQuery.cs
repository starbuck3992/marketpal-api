using MarketPal.Application.Financials.Dtos;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetAnalystEstimates;

public record GetAnalystEstimatesQuery(string Ticker, int Limit, string Period)
    : IRequest<GetAnalystEstimatesResult>;

public record GetAnalystEstimatesResult(
    bool StockFound,
    bool ValidPeriod,
    List<AnalystEstimateDto> Data);
