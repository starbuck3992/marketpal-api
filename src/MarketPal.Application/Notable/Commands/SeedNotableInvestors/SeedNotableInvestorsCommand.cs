using MediatR;

namespace MarketPal.Application.Notable.Commands.SeedNotableInvestors;

public record SeedNotableInvestorsCommand : IRequest<SeedNotableInvestorsResult>;

public record SeedNotableInvestorsResult(
    int Inserted,
    int Updated
);
