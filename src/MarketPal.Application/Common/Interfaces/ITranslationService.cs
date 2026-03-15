namespace MarketPal.Application.Common.Interfaces;

public interface ITranslationService
{
    Task<string> TranslateToCzechAsync(string text, CancellationToken ct = default);
}
