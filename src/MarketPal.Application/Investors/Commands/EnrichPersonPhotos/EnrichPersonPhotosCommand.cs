using MediatR;

namespace MarketPal.Application.Investors.Commands.EnrichPersonPhotos;

/// <summary>
/// Best-effort fills Person.PhotoUrl from Wikipedia lead images (by person/institution
/// name). Skips persons that already have a photo unless <paramref name="Force"/>;
/// ambiguous or missing articles are reported in <c>NoMatchSlugs</c> for manual review
/// (a wrong portrait is worse than an initials avatar). Idempotent and re-runnable.
/// </summary>
public record EnrichPersonPhotosCommand(bool Force = false) : IRequest<EnrichPersonPhotosResult>;

public record EnrichPersonPhotosResult(
    int Scanned,
    int Updated,
    int Skipped,
    List<string> NoMatchSlugs);
