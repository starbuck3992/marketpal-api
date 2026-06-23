using MarketPal.Application.Investors.Dtos;
using MediatR;

namespace MarketPal.Application.Investors.Queries.GetStockInvestors;

public record GetStockInvestorsQuery(string Ticker) : IRequest<StockInvestorsDto?>;
