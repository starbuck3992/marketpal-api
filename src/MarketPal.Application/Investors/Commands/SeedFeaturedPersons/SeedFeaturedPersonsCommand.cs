using MediatR;

namespace MarketPal.Application.Investors.Commands.SeedFeaturedPersons;

public record SeedFeaturedPersonsCommand : IRequest<SeedFeaturedPersonsResult>;

public record SeedFeaturedPersonsResult(
    int InsertedPersons,
    int UpdatedPersons,
    int FlippedFilers,
    int CreatedPlaceholderFilers,
    int RemovedPersons);
