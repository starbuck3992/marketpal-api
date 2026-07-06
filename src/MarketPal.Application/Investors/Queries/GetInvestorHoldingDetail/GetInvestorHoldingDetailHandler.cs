using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Models;
using MarketPal.Application.Investors.Dtos;
using MediatR;

namespace MarketPal.Application.Investors.Queries.GetInvestorHoldingDetail;

public class GetInvestorHoldingDetailHandler(
    InvestorSlugResolver slugResolver,
    IFilerHoldingRepository holdingRepo)
    : IRequestHandler<GetInvestorHoldingDetailQuery, InvestorHoldingDetailDto?>
{
    public async Task<InvestorHoldingDetailDto?> Handle(GetInvestorHoldingDetailQuery request, CancellationToken ct)
    {
        var ticker = request.Ticker.Trim().ToUpperInvariant();
        if (ticker.Length == 0) return null;

        var ctx = await slugResolver.ResolveAsync(request.Slug, ct);
        if (ctx is null) return null;

        // By symbol/ticker, not stock.Id — so an unlinked holding still opens. CUSIP
        // linkage in the import keeps Stock populated for renamed tickers (ZI→GTM);
        // Stock stays null only when the security isn't in our DB at all.
        var holdings = await holdingRepo.GetByFilerAndTickerAsync(ctx.Filer.Id, ticker, ct);
        if (holdings.Count == 0) return null;

        var current = holdings[0];
        var currentPrice = current.Stock?.Quote?.Price;
        var currentDto = InvestorsMapper.ToPositionDto(current, currentPrice);

        decimal? unrealizedGainUsd = (current.AvgPricePaid is > 0 && currentPrice.HasValue)
            ? (currentPrice.Value - current.AvgPricePaid.Value) * current.Shares
            : null;

        var transactions = holdings.Select(InvestorsMapper.ToTransactionDto).ToList();
        var investorRef = InvestorsMapper.ToRefDto(ctx.Filer, ctx.PrimaryPerson);

        var stockDto = current.Stock is { } stock
            ? new StockSummaryDto(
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
                MarketCap: stock.Quote?.MarketCap)
            : null;

        return new InvestorHoldingDetailDto(
            investorRef, stockDto, currentDto, currentDto.PerformanceVsAvgBuy, unrealizedGainUsd, transactions);
    }
}
