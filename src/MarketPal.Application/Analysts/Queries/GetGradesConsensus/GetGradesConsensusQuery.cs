using MarketPal.Application.Analysts.Dtos;
using MediatR;

namespace MarketPal.Application.Analysts.Queries.GetGradesConsensus;

public record GetGradesConsensusQuery(string Ticker) : IRequest<GetGradesConsensusResult>;

public record GetGradesConsensusResult(bool StockFound, GradesConsensusDto? Data);
