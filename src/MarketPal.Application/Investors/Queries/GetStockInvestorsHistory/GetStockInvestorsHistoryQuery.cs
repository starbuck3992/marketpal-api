using MarketPal.Application.Investors.Dtos;
using MediatR;

namespace MarketPal.Application.Investors.Queries.GetStockInvestorsHistory;

public record GetStockInvestorsHistoryQuery(string Ticker) : IRequest<StockInvestorsHistoryDto?>;
