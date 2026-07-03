using Gridify;
using MarketPal.Application.Investors.Dtos;
using MediatR;

namespace MarketPal.Application.Investors.Queries.GetInvestorTransactions;

public record GetInvestorTransactionsQuery(
    string Slug,
    GridifyQuery Grid
) : IRequest<GetInvestorTransactionsResult>;

public record GetInvestorTransactionsResult(
    bool InvestorFound,
    bool ValidGridQuery,
    string? GridError,
    PagedListDto<InvestorTransactionDto>? List);
