using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Tokens.Dtos;
using MediatR;

namespace MarketPal.Application.Tokens.Queries.GetTokenBalance;

public class GetTokenBalanceHandler(IUserRepository userRepository)
    : IRequestHandler<GetTokenBalanceQuery, TokenBalanceDto?>
{
    // Hard-coded for now. Will be derived from the user's entitlement/subscription plan later.
    private const int MonthlyAllocation = 0;

    public async Task<TokenBalanceDto?> Handle(GetTokenBalanceQuery request, CancellationToken ct)
    {
        var user = await userRepository.GetByIdAsync(request.UserId, ct);
        if (user is null) return null;

        return new TokenBalanceDto(
            Balance: user.TokenBalance,
            MonthlyAllocation: MonthlyAllocation,
            ResetsAt: user.NextTokenGrantAt);
    }
}
