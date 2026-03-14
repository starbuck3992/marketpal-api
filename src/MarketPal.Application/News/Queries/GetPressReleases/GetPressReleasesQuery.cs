using MarketPal.Application.News.Dtos;
using MediatR;

namespace MarketPal.Application.News.Queries.GetPressReleases;

public record GetPressReleasesQuery(string Ticker, int Limit, int Page) : IRequest<GetPressReleasesResult>;

public record GetPressReleasesResult(bool StockFound, List<PressReleaseDto> Data);
