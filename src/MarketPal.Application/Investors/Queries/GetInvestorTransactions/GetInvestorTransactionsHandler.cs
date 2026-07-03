using Gridify;
using Gridify.Syntax;
using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Investors.Dtos;
using MarketPal.Domain.Investors;
using MediatR;

namespace MarketPal.Application.Investors.Queries.GetInvestorTransactions;

public class GetInvestorTransactionsHandler(
    InvestorSlugResolver slugResolver,
    IFilerHoldingRepository holdingRepo,
    IGridifyMapper<FilerHolding> gridifyMapper)
    : IRequestHandler<GetInvestorTransactionsQuery, GetInvestorTransactionsResult>
{
    public async Task<GetInvestorTransactionsResult> Handle(GetInvestorTransactionsQuery request, CancellationToken ct)
    {
        var ctx = await slugResolver.ResolveAsync(request.Slug, ct);
        if (ctx is null) return new GetInvestorTransactionsResult(false, true, null, null);

        NormalizeGridQuery(request.Grid);

        List<FilerHolding> rows;
        int total;
        try
        {
            (rows, total) = await holdingRepo.GetTransactionsAsync(ctx.Filer.Id, request.Grid, gridifyMapper, ct);
        }
        catch (GridifyFilteringException ex)
        {
            return new GetInvestorTransactionsResult(true, false, ex.Message, null);
        }
        catch (GridifyMapperException ex)
        {
            return new GetInvestorTransactionsResult(true, false, ex.Message, null);
        }

        var items = rows.Select(InvestorsMapper.ToTransactionFeedDto).ToList();
        var totalPages = total > 0 ? (int)Math.Ceiling(total / (double)request.Grid.PageSize) : 0;

        return new GetInvestorTransactionsResult(
            true, true, null,
            new PagedListDto<InvestorTransactionDto>(items, request.Grid.Page, request.Grid.PageSize, total, totalPages));
    }

    private static void NormalizeGridQuery(GridifyQuery grid)
    {
        grid.Page = Math.Max(1, grid.Page);
        grid.PageSize = Math.Clamp(grid.PageSize == 0 ? 50 : grid.PageSize, 1, 100);
    }
}
