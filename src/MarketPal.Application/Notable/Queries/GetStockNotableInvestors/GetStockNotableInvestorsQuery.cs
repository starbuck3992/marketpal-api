using MarketPal.Application.Notable.Dtos;
using MediatR;

namespace MarketPal.Application.Notable.Queries.GetStockNotableInvestors;

public record GetStockNotableInvestorsQuery(string Ticker)
    : IRequest<StockNotableInvestorsDto?>;
