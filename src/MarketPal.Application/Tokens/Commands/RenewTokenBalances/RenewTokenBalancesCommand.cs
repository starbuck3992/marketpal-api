using MediatR;

namespace MarketPal.Application.Tokens.Commands.RenewTokenBalances;

/// <summary>
/// Daily scheduled job. Refreshes token balance for every user whose NextTokenGrantAt
/// is due, based on their current effective plan (Stripe sub or Patreon role). Users
/// who have lost entitlement get their tokens zeroed and are removed from the renewal loop.
/// </summary>
public record RenewTokenBalancesCommand : IRequest;
