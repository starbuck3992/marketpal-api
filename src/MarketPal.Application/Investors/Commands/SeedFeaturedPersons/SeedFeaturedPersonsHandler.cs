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
        var repointedFilerIds = new HashSet<Guid>();

        foreach (var record in records)
        {
            var filerId = trackedFilers[record.PrimaryFilerCik].Id;

            if (trackedPersons.TryGetValue(record.Slug, out var existing))
            {
                // A changed CIK repoints the person; the old filer is un-featured
                // by the reconciliation below unless another record still uses it.
                if (existing.PrimaryFilerId != filerId)
                    repointedFilerIds.Add(existing.PrimaryFilerId);

                existing.Name = record.Name;
                existing.PrimaryFilerId = filerId;
                existing.Role = record.Role;
                existing.Style = record.Style;
                existing.StyleLabel = record.StyleLabel;
                existing.Bio = record.Bio;
                existing.BioCs = record.BioCs;
                // Null in the seed means "no manual override" — never clear a
                // photo the Wikipedia enricher filled.
                if (record.PhotoUrl is not null)
                {
                    existing.PhotoUrl = record.PhotoUrl;
                    existing.PhotoAttribution = record.PhotoAttribution;
                }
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
                    PhotoUrl = record.PhotoUrl,
                    PhotoAttribution = record.PhotoAttribution,
                    CreatedAt = now,
                    UpdatedAt = now
                });
                insertedPersons++;
            }
        }

        // Reconcile removals: the persons table is seed-owned, so anyone no longer
        // in the seed gets removed and their filer un-featured (unless another seed
        // record still points at that filer) — dropping them from the curated list.
        var seedSlugs = slugs.ToHashSet();
        var seededFilerIds = records.Select(r => trackedFilers[r.PrimaryFilerCik].Id).ToHashSet();
        var obsoletePersons = (await personRepo.GetAllAsync(ct))
            .Where(p => !seedSlugs.Contains(p.Slug))
            .ToList();

        foreach (var obsolete in obsoletePersons)
        {
            personRepo.Remove(obsolete);
            repointedFilerIds.Add(obsolete.PrimaryFilerId);
        }

        // Un-feature filers that lost their person (removed or repointed to a new CIK).
        foreach (var orphanedFilerId in repointedFilerIds.Where(id => !seededFilerIds.Contains(id)))
        {
            var filer = await filerRepo.GetByIdAsync(orphanedFilerId, ct);
            if (filer is not null && filer.IsFeatured)
            {
                filer.IsFeatured = false;
                filer.UpdatedAt = now;
            }
        }

        await personRepo.SaveChangesAsync(ct);

        logger.LogInformation(
            "SeedFeaturedPersons completed — persons: +{Inserted}/~{Updated}/-{Removed}, filers flipped: {Flipped}, placeholder filers created: {Placeholder}",
            insertedPersons, updatedPersons, obsoletePersons.Count, flippedFilers, createdPlaceholderFilers);

        return new SeedFeaturedPersonsResult(insertedPersons, updatedPersons, flippedFilers, createdPlaceholderFilers, obsoletePersons.Count);
    }
}
