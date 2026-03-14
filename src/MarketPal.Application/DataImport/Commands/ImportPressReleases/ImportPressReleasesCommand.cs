using MediatR;

namespace MarketPal.Application.DataImport.Commands.ImportPressReleases;

public record ImportPressReleasesCommand(int Page = 0, int Limit = 100) : IRequest;
