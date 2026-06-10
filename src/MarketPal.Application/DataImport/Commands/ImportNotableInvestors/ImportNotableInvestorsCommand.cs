using MediatR;

namespace MarketPal.Application.DataImport.Commands.ImportNotableInvestors;

public record ImportNotableInvestorsCommand(
    string? Cik = null,
    int MaxQuarters = 8
) : IRequest;
