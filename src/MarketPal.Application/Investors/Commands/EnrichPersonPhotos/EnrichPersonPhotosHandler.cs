using MarketPal.Application.Common.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging;

namespace MarketPal.Application.Investors.Commands.EnrichPersonPhotos;

public class EnrichPersonPhotosHandler(
    IPersonRepository personRepo,
    IWikipediaClient wikipedia,
    ILogger<EnrichPersonPhotosHandler> logger)
    : IRequestHandler<EnrichPersonPhotosCommand, EnrichPersonPhotosResult>
{
    public async Task<EnrichPersonPhotosResult> Handle(EnrichPersonPhotosCommand request, CancellationToken ct)
    {
        var persons = await personRepo.GetAllAsync(ct);
        var now = DateTime.UtcNow;

        var updated = 0;
        var skipped = 0;
        var noMatch = new List<string>();

        foreach (var person in persons)
        {
            if (!request.Force && person.PhotoUrl is not null)
            {
                skipped++;
                continue;
            }

            var image = await wikipedia.GetLeadImageAsync(person.Name, ct);
            if (image is null)
            {
                // On force, clear an enricher-written photo that no longer validates
                // (e.g. an earlier wrong-person match). Manual seed overrides are
                // re-applied by the seed command, so nothing curated is lost.
                if (request.Force && person.PhotoUrl is not null)
                {
                    person.PhotoUrl = null;
                    person.PhotoAttribution = null;
                    person.UpdatedAt = now;
                    updated++;
                }
                noMatch.Add(person.Slug);
                continue;
            }

            person.PhotoUrl = image.ImageUrl;
            person.PhotoAttribution = $"Wikipedia: {image.PageUrl}";
            person.UpdatedAt = now;
            updated++;
        }

        if (updated > 0)
            await personRepo.SaveChangesAsync(ct);

        logger.LogInformation(
            "EnrichPersonPhotos: {Updated} updated, {Skipped} skipped (existing photo), no match: {NoMatch}",
            updated, skipped, noMatch.Count == 0 ? "none" : string.Join(", ", noMatch));

        return new EnrichPersonPhotosResult(persons.Count, updated, skipped, noMatch);
    }
}
