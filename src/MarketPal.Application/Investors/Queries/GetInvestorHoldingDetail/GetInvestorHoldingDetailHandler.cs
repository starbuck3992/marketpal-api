using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Models;
using MarketPal.Application.Investors.Dtos;
using MediatR;

namespace MarketPal.Application.Investors.Queries.GetInvestorHoldingDetail;

public class GetInvestorHoldingDetailHandler(
    InvestorSlugResolver slugResolver,
    IFilerHoldingRepository holdingRepo,
    IStockRepository stockRepo)
    : IRequestHandler<GetInvestorHoldingDetailQuery, InvestorHoldingDetailDto?>
{
    public async Task<InvestorHoldingDetailDto?> Handle(GetInvestorHoldingDetailQuery request, CancellationToken ct)
    {
        var ticker = request.Ticker.Trim().ToUpperInvariant();
        if (ticker.Length == 0) return null;

        var ctx = await slugResolver.ResolveAsync(request.Slug, ct);
        if (ctx is null) return null;

        var stock = await stockRepo.GetByTickerAsync(ticker, ct);
        if (stock is null) return null;

        var holdings = await holdingRepo.GetByFilerAndStockAsync(ctx.Filer.Id, stock.Id, ct);
        if (holdings.Count == 0) return null;

        var current = holdings[0];
        var currentPrice = stock.Quote?.Price;
        var currentDto = InvestorsMapper.ToPositionDto(current, currentPrice);

        decimal? unrealizedGainUsd = (current.AvgPricePaid is > 0 && currentPrice.HasValue)
            ? (currentPrice.Value - current.AvgPricePaid.Value) * current.Shares
            : null;

        var transactions = holdings.Select(InvestorsMapper.ToTransactionDto).ToList();

        var investorRef = InvestorsMapper.ToRefDto(ctx.Filer, ctx.PrimaryPerson);

        var stockDto = new StockSummaryDto(
            Id: stock.Id,
            Ticker: stock.Ticker,
            Name: stock.Name,
            Exchange: stock.Exchange,
            Sector: stock.Sector,
            Currency: stock.Currency,
            LogoUrl: stock.LogoUrl,
            Price: stock.Quote?.Price,
            Change: stock.Quote?.Change,
            ChangePct: stock.Quote?.ChangePct,
            MarketCap: stock.Quote?.MarketCap);

        return new InvestorHoldingDetailDto(
            investorRef, stockDto, currentDto, currentDto.PerformanceVsAvgBuy, unrealizedGainUsd, transactions);
    }
}
