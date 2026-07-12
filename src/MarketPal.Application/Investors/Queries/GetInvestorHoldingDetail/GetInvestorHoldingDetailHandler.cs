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
        var cusip = request.Cusip.Trim().ToUpperInvariant();
        if (cusip.Length == 0) return null;

        var ctx = await slugResolver.ResolveAsync(request.Slug, ct);
        if (ctx is null) return null;

        // By CUSIP (the immutable per-holding key), not stock.Id — so an unlinked or
        // symbol-less holding still opens its transactions. Stock is null when the security
        // isn't in our DB / the CUSIP didn't match a stock; the FE placeholders that.
        var holdings = await holdingRepo.GetByFilerAndCusipAsync(ctx.Filer.Id, cusip, ct);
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
