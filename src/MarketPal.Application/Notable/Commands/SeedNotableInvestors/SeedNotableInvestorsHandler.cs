using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Notable;
using MediatR;

namespace MarketPal.Application.Notable.Commands.SeedNotableInvestors;

public class SeedNotableInvestorsHandler(INotableInvestorRepository repo)
    : IRequestHandler<SeedNotableInvestorsCommand, SeedNotableInvestorsResult>
{
    public async Task<SeedNotableInvestorsResult> Handle(
        SeedNotableInvestorsCommand request, CancellationToken ct)
    {
        var seed = NotableInvestorSeed.Records;

        var existingByCik = await repo.GetByCiksAsync(
            seed.Select(s => s.Cik).ToList(), ct);

        var now = DateTime.UtcNow;
        var inserted = 0;
        var updated = 0;

        foreach (var record in seed)
        {
            if (existingByCik.TryGetValue(record.Cik, out var existing))
            {
                // Preserve admin state — IsActive, IsPublic, LastSyncedAt are operator-managed.
                existing.Slug = record.Slug;
                existing.Name = record.Name;
                existing.FundName = record.FundName;
                existing.Style = record.Style;
                existing.StyleLabel = record.StyleLabel;
                existing.Bio = record.Bio;
                existing.BioCs = record.BioCs;
                existing.AvatarColor = record.AvatarColor;
                existing.UpdatedAt = now;
                updated++;
            }
            else
            {
                repo.Add(new NotableInvestor
                {
                    Id = Guid.NewGuid(),
                    Cik = record.Cik,
                    Slug = record.Slug,
                    Name = record.Name,
                    FundName = record.FundName,
                    Style = record.Style,
                    StyleLabel = record.StyleLabel,
                    Bio = record.Bio,
                    BioCs = record.BioCs,
                    AvatarColor = record.AvatarColor,
                    IsActive = true,
                    IsPublic = true,
                    CreatedAt = now,
                    UpdatedAt = now
                });
                inserted++;
            }
        }

        await repo.SaveChangesAsync(ct);

        return new SeedNotableInvestorsResult(inserted, updated);
    }
}
