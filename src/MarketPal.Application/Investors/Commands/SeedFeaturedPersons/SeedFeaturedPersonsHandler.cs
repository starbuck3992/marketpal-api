using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Investors.Commands.SeedFeaturedPersons.Seed;
using MarketPal.Domain.Investors;
using MediatR;
using Microsoft.Extensions.Logging;

namespace MarketPal.Application.Investors.Commands.SeedFeaturedPersons;

public class SeedFeaturedPersonsHandler(
    IFilerRepository filerRepo,
    IPersonRepository personRepo,
    ILogger<SeedFeaturedPersonsHandler> logger)
    : IRequestHandler<SeedFeaturedPersonsCommand, SeedFeaturedPersonsResult>
{
    public async Task<SeedFeaturedPersonsResult> Handle(SeedFeaturedPersonsCommand request, CancellationToken ct)
    {
        var records = FeaturedPersonSeed.Records;
        logger.LogInformation("SeedFeaturedPersons started — {Count} records", records.Count);

        var reservedSeedSlugs = records.Where(r => SlugUtility.IsReserved(r.Slug)).Select(r => r.Slug).ToList();
        if (reservedSeedSlugs.Count > 0)
        {
            throw new InvalidOperationException(
                $"Seed contains reserved slugs that collide with route segments: {string.Join(", ", reservedSeedSlugs)}");
        }

        var ciks = records.Select(r => r.PrimaryFilerCik).Distinct().ToList();
        var trackedFilers = await filerRepo.GetTrackedByCiksAsync(ciks, ct);

        var now = DateTime.UtcNow;
        var flippedFilers = 0;
        var createdPlaceholderFilers = 0;

        foreach (var cik in ciks)
        {
            if (trackedFilers.TryGetValue(cik, out var existing))
            {
                if (!existing.IsFeatured)
                {
                    existing.IsFeatured = true;
                    existing.UpdatedAt = now;
                    flippedFilers++;
                }
                continue;
            }

            var placeholder = new Filer
            {
                Id = Guid.NewGuid(),
                Cik = cik,
                Slug = SlugUtility.Slugify($"cik-{cik}"),
                Name = $"Unknown filer ({cik})",
                IsFeatured = true,
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            };
            filerRepo.Add(placeholder);
            trackedFilers[cik] = placeholder;
            createdPlaceholderFilers++;
        }

        await filerRepo.SaveChangesAsync(ct);

        var slugs = records.Select(r => r.Slug).ToList();
        var trackedPersons = await personRepo.GetTrackedBySlugsAsync(slugs, ct);

        var insertedPersons = 0;
        var updatedPersons = 0;

        foreach (var record in records)
        {
            var filerId = trackedFilers[record.PrimaryFilerCik].Id;

            if (trackedPersons.TryGetValue(record.Slug, out var existing))
            {
                existing.Name = record.Name;
                existing.PrimaryFilerId = filerId;
                existing.Role = record.Role;
                existing.Style = record.Style;
                existing.StyleLabel = record.StyleLabel;
                existing.Bio = record.Bio;
                existing.BioCs = record.BioCs;
                existing.UpdatedAt = now;
                updatedPersons++;
            }
            else
            {
                personRepo.Add(new Person
                {
                    Id = Guid.NewGuid(),
                    Slug = record.Slug,
                    Name = record.Name,
                    PrimaryFilerId = filerId,
                    Role = record.Role,
                    Style = record.Style,
                    StyleLabel = record.StyleLabel,
                    Bio = record.Bio,
                    BioCs = record.BioCs,
                    CreatedAt = now,
                    UpdatedAt = now
                });
                insertedPersons++;
            }
        }

        await personRepo.SaveChangesAsync(ct);

        logger.LogInformation(
            "SeedFeaturedPersons completed — persons: +{Inserted}/~{Updated}, filers flipped: {Flipped}, placeholder filers created: {Placeholder}",
            insertedPersons, updatedPersons, flippedFilers, createdPlaceholderFilers);

        return new SeedFeaturedPersonsResult(insertedPersons, updatedPersons, flippedFilers, createdPlaceholderFilers);
    }
}
