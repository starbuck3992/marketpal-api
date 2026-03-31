using MarketPal.Application.Analysts.Dtos;
using MediatR;

namespace MarketPal.Application.Analysts.Queries.GetPriceTargetConsensus;

public record GetPriceTargetConsensusQuery(string Ticker) : IRequest<GetPriceTargetConsensusResult>;

public record GetPriceTargetConsensusResult(bool StockFound, PriceTargetConsensusDto? Data);
