using System.Text.Json;
using MarketPal.Application.Ai.Dtos;
using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Ai;
using MarketPal.Domain.Auth;
using MediatR;

namespace MarketPal.Application.Ai.Commands.GetOrGenerateInsiderSummary;

public class GetOrGenerateInsiderSummaryHandler(
    IInsiderTradeRepository insiderTradeRepository,
    IAiSummaryRepository aiSummaryRepository,
    IUserRepository userRepository,
    ISummaryLocalizer localizer,
    IInsiderSummaryGenerator summaryGenerator)
    : IRequestHandler<GetOrGenerateInsiderSummaryCommand, GetOrGenerateInsiderSummaryResult>
{
    private const int Cost = TokenCosts.InsiderSummary;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<GetOrGenerateInsiderSummaryResult> Handle(
        GetOrGenerateInsiderSummaryCommand request, CancellationToken ct)
    {
        // 1. The insider trade (the anchor) must exist. The id is the API handle; the cache is keyed on
        //    the stable (stockId, transactionDate) so all same-day trades resolve to one summary.
        var anchor = await insiderTradeRepository.GetByIdWithStockAsync(request.InsiderTradeId, ct);
        if (anchor is null)
            return new GetOrGenerateInsiderSummaryResult(GetOrGenerateInsiderSummaryOutcome.NotFound);

        var anchorDate = DateOnly.FromDateTime(anchor.TransactionDate);
        var language = await userRepository.GetLanguageAsync(request.UserId, ct) ?? UserLanguages.Default;
        var targetKey = AiSummaryTypes.InsiderTargetKey(anchor.StockId, anchorDate);
        var existing = await aiSummaryRepository.FindAsync(AiSummaryTypes.Insider, targetKey, ct);

        // 2. Already unlocked by this user → free.
        if (existing is not null && await aiSummaryRepository.IsUnlockedAsync(request.UserId, existing.Id, ct))
            return new GetOrGenerateInsiderSummaryResult(
                GetOrGenerateInsiderSummaryOutcome.AlreadyUnlocked,
                await localizer.LocalizeAsync<InsiderSummaryContentDto>(existing, language, ct));

        // 3. Charge the piece price (covers both unlock-cached and generate-new).
        if (!await userRepository.TryDebitTokensAsync(request.UserId, Cost, ct))
        {
            var user = await userRepository.GetByIdAsync(request.UserId, ct);
            return new GetOrGenerateInsiderSummaryResult(
                GetOrGenerateInsiderSummaryOutcome.InsufficientTokens,
                CurrentBalance: user?.TokenBalance ?? 0,
                RequiredAmount: Cost);
        }

        try
        {
            var now = DateTime.UtcNow;

            // 3a. Cache hit, not yet unlocked for this user → just record the unlock (no AI cost to us).
            if (existing is not null)
            {
                aiSummaryRepository.AddUnlock(new AiSummaryUnlock
                {
                    Id = Guid.NewGuid(),
                    UserId = request.UserId,
                    AiSummaryId = existing.Id,
                    CreatedAt = now,
                    UpdatedAt = now
                });
                await aiSummaryRepository.SaveChangesAsync(ct);

                return new GetOrGenerateInsiderSummaryResult(
                    GetOrGenerateInsiderSummaryOutcome.Unlocked,
                    await localizer.LocalizeAsync<InsiderSummaryContentDto>(existing, language, ct));
            }

            // 3b. Cache miss → gather the windowed activity, call Claude, persist shared summary + this user's unlock.
            var content = await summaryGenerator.GenerateAsync(anchor, anchorDate, ct);

            var summary = new AiSummary
            {
                Id = Guid.NewGuid(),
                SummaryType = AiSummaryTypes.Insider,
                TargetKey = targetKey,
                Content = JsonSerializer.Serialize(content, JsonOptions),
                CreatedAt = now,
                UpdatedAt = now
            };
            aiSummaryRepository.AddSummary(summary);
            aiSummaryRepository.AddUnlock(new AiSummaryUnlock
            {
                Id = Guid.NewGuid(),
                UserId = request.UserId,
                AiSummaryId = summary.Id,
                CreatedAt = now,
                UpdatedAt = now
            });
            await aiSummaryRepository.SaveChangesAsync(ct);

            return new GetOrGenerateInsiderSummaryResult(
                GetOrGenerateInsiderSummaryOutcome.Generated,
                await localizer.LocalizeAsync<InsiderSummaryContentDto>(summary, language, ct));
        }
        catch
        {
            // Refund on any failure after the debit. CancellationToken.None so the refund lands even if
            // the caller cancelled. (A rare concurrent first-generation can hit the unique
            // (SummaryType, TargetKey) constraint here → that user is refunded and can retry, which
            // then takes the cache-hit path.)
            await userRepository.AddTokensAsync(request.UserId, Cost, CancellationToken.None);
            throw;
        }
    }
}
